using abc.Data;
using abc.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace abc.Controllers
{
    public class ManagerController : Controller
    {
        private readonly DatmonQRDbContext _context;

        public ManagerController(DatmonQRDbContext context)
        {
            _context = context;
        }

        public IActionResult Revenue()
        {
            var now = DateTime.Now;
            var start = now.Date.AddDays(-6);

            // 👉 Lấy danh sách các hóa đơn đã thanh toán thành công trong 7 ngày gần nhất
            var payments = _context.Payments
                .Include(p => p.Order)
                .Where(p => p.CreatedAt.Date >= start && p.Status == "Thanh toán thành công")
                .ToList();

            // 👉 Tính doanh thu theo ngày dựa trên bảng Payments
            var revenueByDay = Enumerable.Range(0, 7)
                .Select(offset => {
                    var date = start.AddDays(offset);
                    return new
                    {
                        Date = date,
                        Total = payments
                            .Where(p => p.CreatedAt.Date == date)
                            .Sum(p => p.Amount)
                    };
                }).ToList();

            int totalOrders = payments.Select(p => p.OrderID).Distinct().Count();
            int totalItemsSold = _context.OrderItems
                .Where(oi => payments.Select(p => p.OrderID).Contains(oi.OrderID))
                .Sum(oi => oi.Quantity);

            decimal avgItemsPerOrder = totalOrders > 0 ? (decimal)totalItemsSold / totalOrders : 0;
            decimal avgRevenuePerOrder = totalOrders > 0
                ? payments.Sum(p => p.Amount) / totalOrders
                : 0;

            // 👉 Món ăn bán chạy nhất dựa trên các đơn hàng đã thanh toán
            var bestSellingItems = _context.OrderItems
                .Where(oi => payments.Select(p => p.OrderID).Contains(oi.OrderID))
                .GroupBy(oi => oi.MenuItemID)
                .Select(g => new
                {
                    MenuItemID = g.Key,
                    Quantity = g.Sum(oi => oi.Quantity),
                    Name = _context.MenuItems
                        .Where(m => m.MenuItemID == g.Key)
                        .Select(m => m.Name)
                        .FirstOrDefault() ?? "(Không rõ)"
                })
                .OrderByDescending(x => x.Quantity)
                .Take(5)
                .ToList();

            ViewBag.BestSellingItems = bestSellingItems;
            ViewBag.RevenueByDay = revenueByDay;
            ViewBag.TotalOrders = totalOrders;
            ViewBag.TotalItemsSold = totalItemsSold;
            ViewBag.AvgItemsPerOrder = avgItemsPerOrder;
            ViewBag.AvgRevenuePerOrder = avgRevenuePerOrder;

            return View();
        }


        public async Task<IActionResult> Orders(string status)
        {
            var ordersQuery = _context.Orders
                .Include(o => o.Table)
                .OrderByDescending(o => o.CreatedAt)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                ordersQuery = ordersQuery.Where(o => o.Status == status);
            }

            var orders = await ordersQuery.ToListAsync();

            return View(orders);
        }

        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Table)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        public async Task<IActionResult> Payments()
        {
            var payments = await _context.Payments
                .Include(p => p.Order)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(payments);
        }

        [HttpPost]
        public async Task<IActionResult> DeletePayment(int id)
        {
            var payment = await _context.Payments.FindAsync(id);
            if (payment == null)
                return NotFound();

            _context.Payments.Remove(payment);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "✔️ Đã xoá thanh toán.";
            return RedirectToAction("Payments");
        }


        public IActionResult Dashboard()
        {
            return RedirectToAction("Revenue");
        }

        public async Task<IActionResult> Categories(int? categoryId)
        {
            var categories = await _context.Categories.ToListAsync();
            var selectedCategory = categoryId != null
                ? await _context.Categories.FindAsync(categoryId)
                : null;

            var menuItems = categoryId != null
                ? await _context.MenuItems
                    .Where(m => m.CategoryID == categoryId)
                    .ToListAsync()
                : new List<MenuItem>();

            ViewBag.SelectedCategory = selectedCategory;
            ViewBag.SelectedCategoryId = categoryId;
            ViewBag.MenuItems = menuItems;

            return View(categories);
        }

        [HttpGet]
        public IActionResult CreateMenuItem(int categoryId)
        {
            ViewBag.CategoryName = _context.Categories.Find(categoryId)?.CategoryName;

            var model = new MenuItem
            {
                CategoryID = categoryId,
                IsAvailable = true // mặc định khi mở form là "Còn bán"
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> CreateMenuItem(MenuItem model, IFormFile ImageFile)
        {
            // Đảm bảo CategoryID được set đúng từ form
            if (model.CategoryID <= 0)
            {
                ModelState.AddModelError("CategoryID", "CategoryID không hợp lệ");
            }

            // Đảm bảo MenuItemID = 0 cho món mới
            model.MenuItemID = 0;

            // Loại bỏ validation cho navigation properties
            ModelState.Remove("Category");
            ModelState.Remove("OrderItems");

            // Đảm bảo Price hợp lệ
            if (model.Price <= 0)
            {
                ModelState.AddModelError("Price", "Giá phải lớn hơn 0");
            }

            // Đảm bảo Name hợp lệ
            if (string.IsNullOrWhiteSpace(model.Name))
            {
                ModelState.AddModelError("Name", "Tên món không được để trống");
            }

            // Đảm bảo Description không null
            if (model.Description == null)
            {
                model.Description = string.Empty;
            }

            if (ModelState.IsValid)
            {
                // Xử lý ảnh nếu có
                if (ImageFile != null && ImageFile.Length > 0)
                {
                    var fileName = Path.GetFileName(ImageFile.FileName);
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images", fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await ImageFile.CopyToAsync(stream);
                    }

                    model.ImageUrl = "/images/" + fileName;
                }
                else
                {
                    // Ảnh mặc định nếu không upload
                    model.ImageUrl = "/images/default-food.jpg";
                }

                // Lưu món ăn mới
                _context.MenuItems.Add(model);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "🎉 Món ăn đã được thêm thành công!";
                return RedirectToAction("CreateMenuItem", new { categoryId = model.CategoryID });
            }

            // Gửi lại dữ liệu và báo lỗi nếu có
            Console.WriteLine("=== CreateMenuItem ModelState Errors ===");
            foreach (var modelState in ModelState.Values)
            {
                foreach (var error in modelState.Errors)
                {
                    Console.WriteLine($"Error: {error.ErrorMessage}");
                }
            }
            Console.WriteLine("=== End CreateMenuItem ModelState Errors ===");

            ViewBag.CategoryName = _context.Categories.Find(model.CategoryID)?.CategoryName;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditMenuItem(int id)
        {
            var item = await _context.MenuItems.FindAsync(id);
            if (item == null)
                return NotFound();

            ViewBag.CategoryName = _context.Categories.Find(item.CategoryID)?.CategoryName;
            return View(item);
        }

        [HttpPost]
        public async Task<IActionResult> EditMenuItem(MenuItem model, IFormFile? ImageFile)
        {
            ModelState.Remove("Category");
            ModelState.Remove("OrderItems");

            if (ModelState.IsValid)
            {
                var existing = await _context.MenuItems.FindAsync(model.MenuItemID);
                if (existing == null)
                    return NotFound();

                existing.Name = model.Name;
                existing.Description = model.Description;
                existing.Price = model.Price;
                existing.IsAvailable = model.IsAvailable;

                if (ImageFile != null && ImageFile.Length > 0)
                {
                    var fileName = Path.GetFileName(ImageFile.FileName);
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images", fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await ImageFile.CopyToAsync(stream);
                    }
                    existing.ImageUrl = "/images/" + fileName;
                }
                else
                {
                    // Nếu không chọn ảnh mới, giữ lại đường dẫn ảnh cũ từ hidden field
                    existing.ImageUrl = model.ImageUrl;
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "✔️ Món ăn đã được cập nhật!";
                return RedirectToAction("Categories", new { categoryId = existing.CategoryID });
            }

            ViewBag.CategoryName = _context.Categories.Find(model.CategoryID)?.CategoryName;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> DeleteMenuItem(int id)
        {
            var item = await _context.MenuItems.FindAsync(id);
            if (item == null)
                return NotFound();

            int categoryId = item.CategoryID;
                
            _context.MenuItems.Remove(item);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "🗑 Món ăn đã được xoá thành công!";
            return RedirectToAction("Categories", new { categoryId = categoryId });
        }

        [HttpGet]
        public IActionResult CreateCategory()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateCategory(Category category)
        {
            // Log chi tiết lỗi để debug
            if (!ModelState.IsValid)
            {
                Console.WriteLine("=== ModelState Errors ===");
                foreach (var modelState in ModelState.Values)
                {
                    foreach (var error in modelState.Errors)
                    {
                        Console.WriteLine($"Error: {error.ErrorMessage}");
                    }
                }
                Console.WriteLine("=== End ModelState Errors ===");
            }

            if (ModelState.IsValid)
            {
                _context.Categories.Add(category);
                _context.SaveChanges();

                TempData["SuccessMessage"] = "🎉 Danh mục đã được thêm thành công!";
                return RedirectToAction("Categories");
            }

            // Nếu có lỗi thì giữ lại dữ liệu để hiển thị lại form
            return View(category);
        }

        [HttpGet]
        public IActionResult EditCategory(int id)
        {
            var category = _context.Categories.Find(id);
            if (category == null)
                return NotFound();

            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditCategory(Category model)
        {
            if (ModelState.IsValid)
            {
                var existing = _context.Categories.Find(model.CategoryID);
                if (existing == null)
                    return NotFound();

                existing.CategoryName = model.CategoryName;
                _context.SaveChanges();

                TempData["SuccessMessage"] = "✔️ Danh mục đã được cập nhật!";
                return RedirectToAction("Categories");
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult DeleteCategory(int id)
        {
            var category = _context.Categories.Find(id);
            if (category == null)
                return NotFound();

            // Nếu danh mục có món ăn liên kết thì có thể kiểm tra và cấm xóa
            bool hasMenuItems = _context.MenuItems.Any(m => m.CategoryID == id);
            if (hasMenuItems)
            {
                TempData["ErrorMessage"] = "⚠️ Không thể xóa danh mục vì có món ăn đang sử dụng.";
                return RedirectToAction("Categories");
            }

            _context.Categories.Remove(category);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "🗑 Danh mục đã được xóa!";
            return RedirectToAction("Categories");
        }
        public async Task<IActionResult> Employeelist()
        {
            var users = await _context.Users
                .Where(u => u.Role != "Quản lý")
                .ToListAsync();
            return View(users);
        }

        // GET: Users/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Users/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserCreateViewModel vm)
        {
            if (vm.Role == "Quản lý")
            {
                ModelState.AddModelError("Role", "Không thể tạo tài khoản quản lý từ đây.");
            }

            bool usernameExists = await _context.Users.AnyAsync(u => u.Username == vm.Username);
            if (usernameExists)
            {
                ModelState.AddModelError("Username", "Tên đăng nhập đã tồn tại. Vui lòng chọn tên khác.");
            }

            if (ModelState.IsValid)
            {
                var user = new User
                {
                    Username = vm.Username,
                    Password = vm.Password,
                    FullName = vm.FullName,
                    Role = vm.Role
                };
                _context.Add(user);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Employeelist));
            }

            return View(vm);
        }



        // GET: Users/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var user = await _context.Users.FindAsync(id);
            if (user == null || user.Role == "Quản lý") return NotFound();

            var vm = new UserEditViewModel
            {
                UserID = user.UserID,
                Username = user.Username,
                FullName = user.FullName,
                Role = user.Role
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UserEditViewModel vm)
        {
            if (id != vm.UserID) return NotFound();

            // Kiểm tra Username duy nhất
            bool usernameExists = await _context.Users
                .AnyAsync(u => u.Username == vm.Username && u.UserID != vm.UserID);

            if (usernameExists)
            {
                ModelState.AddModelError("Username", "Tên đăng nhập đã tồn tại. Vui lòng chọn tên khác.");
            }

            // Nếu người dùng nhập Password mới → cần xác nhận và kiểm tra
            if (!string.IsNullOrWhiteSpace(vm.Password))
            {
                if (string.IsNullOrWhiteSpace(vm.CurrentPassword))
                {
                    ModelState.AddModelError("CurrentPassword", "Bạn phải nhập mật khẩu hiện tại để đổi mật khẩu.");
                }
                else
                {
                    var userCheck = await _context.Users.FindAsync(id);
                    if (userCheck == null) return NotFound();

                    if (vm.CurrentPassword != userCheck.Password)
                    {
                        ModelState.AddModelError("CurrentPassword", "Mật khẩu hiện tại không đúng.");
                    }
                }

                if (vm.Password != vm.ConfirmPassword)
                {
                    ModelState.AddModelError("ConfirmPassword", "Mật khẩu xác nhận không khớp.");
                }
            }

            // Kiểm tra lại tổng thể
            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            user.Username = vm.Username;
            user.FullName = vm.FullName;
            user.Role = vm.Role;

            if (!string.IsNullOrWhiteSpace(vm.Password))
            {
                user.Password = vm.Password;
            }

            _context.Update(user);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Employeelist));
        }


        // GET: Users/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var user = await _context.Users.FirstOrDefaultAsync(m => m.UserID == id);
            if (user == null) return NotFound();

            return View(user);
        }

        // POST: Users/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _context.Users.FindAsync(id);
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Employeelist));
        }

        private bool UserExists(int id)
        {
            return _context.Users.Any(e => e.UserID == id);
        }

        public async Task<IActionResult> Evalute()
        {
            var evaluates = await _context.Evaluate
                .Include(e => e.Order)
                    .ThenInclude(o => o.Customer)
                .Include(e => e.Order)
                    .ThenInclude(o => o.Table)
                .Select(e => new EvaluateViewModel
                {
                    EvaluateID = e.EvaluateID,
                    OrderID = e.OrderID,
                    CustomerName = e.Order.Customer.FullName,
                    TableNumber = e.Order.Table.TableNumber,
                    Rating = e.Rating ?? 0,
                    EvaluateMessage = e.EvaluateMessage,
                    CreatedAt = e.CreatedAt
                })
                .ToListAsync();

            return View(evaluates);
        }

        public async Task<IActionResult> DeleteEvalute(int? id)
        {
            if (id == null) return NotFound();

            var evaluate = await _context.Evaluate
                .Include(e => e.Order)
                    .ThenInclude(o => o.Customer)
                .FirstOrDefaultAsync(m => m.EvaluateID == id.Value);

            if (evaluate == null) return NotFound();

            return View(evaluate);
        }


        [HttpPost, ActionName("DeleteEvalute")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEvaluteConfirmed(int EvaluateID)
        {
            var evaluate = await _context.Evaluate.FindAsync(EvaluateID);
            if (evaluate == null)
            {
                return NotFound();
            }

            _context.Evaluate.Remove(evaluate);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Evalute));
        }
    }
}
