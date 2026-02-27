using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using abc.Data;
using abc.Models;
using abc.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
//using System.Net.Mail;
using MailKit.Net.Smtp;
using MimeKit;


namespace abc.Controllers
{
    public class CustomerController : Controller
    {
        private readonly DatmonQRDbContext _context;
        private readonly IHubContext<OrderHub> _orderHubContext;

        public CustomerController(DatmonQRDbContext context, IHubContext<OrderHub> orderHubContext)
        {
            _context = context;
            _orderHubContext = orderHubContext;
        }

        public IActionResult Dashboard(int tableId)
        {
            // ✅ Tạo session key duy nhất cho từng bàn
            var tableSessionKey = $"Table_{tableId}_Session";
            var currentTableSession = HttpContext.Session.GetString(tableSessionKey);
            var currentTableId = HttpContext.Session.GetInt32("TableID");
            
            // Nếu chuyển từ bàn khác sang bàn này
            if (currentTableId != null && currentTableId != tableId)
            {
                // Xóa session cũ của bàn trước
                var oldTableSessionKey = $"Table_{currentTableId}_Session";
                var oldTableSessionId = HttpContext.Session.GetString(oldTableSessionKey);
                if (!string.IsNullOrEmpty(oldTableSessionId))
                {
                    HttpContext.Session.Remove($"Session_{oldTableSessionId}_CustomerID");
                    HttpContext.Session.Remove($"Session_{oldTableSessionId}_CustomerName");
                    HttpContext.Session.Remove($"Session_{oldTableSessionId}_TableID");
                    HttpContext.Session.Remove($"Session_{oldTableSessionId}_Created");
                }
                
                // Xóa thông tin customer cũ
                HttpContext.Session.Remove("CustomerID");
                HttpContext.Session.Remove("CustomerName");
                
                Console.WriteLine($"Switched from table {currentTableId} to table {tableId}, cleared old session");
            }
            
            // Nếu chưa có session cho bàn này hoặc session đã hết hạn
            if (string.IsNullOrEmpty(currentTableSession))
            {
                // Tạo session mới cho bàn này
                var newSessionId = $"session_{tableId}_{DateTime.Now.Ticks}";
                HttpContext.Session.SetString(tableSessionKey, newSessionId);
                HttpContext.Session.SetString($"Session_{newSessionId}_TableID", tableId.ToString());
                HttpContext.Session.SetString($"Session_{newSessionId}_Created", DateTime.Now.ToString());
                
                Console.WriteLine($"Created new session {newSessionId} for table {tableId}");
            }
            
            // Luôn set TableID cho session hiện tại
            HttpContext.Session.SetInt32("TableID", tableId);
            
            // ✅ Chỉ kiểm tra bàn đã có khách khi khách hàng mới vào bàn (chưa có customer info trong session)
            var tableSessionId = HttpContext.Session.GetString(tableSessionKey);
            var sessionCustomerId = HttpContext.Session.GetInt32($"Session_{tableSessionId}_CustomerID");
            
            // Nếu khách hàng đã có thông tin trong session → cho phép truy cập
            if (sessionCustomerId != null)
            {
                Console.WriteLine($"Customer {sessionCustomerId} already has session for table {tableId}");
                return View();
            }

            // Chỉ kiểm tra bàn đã có khách khi khách hàng mới vào bàn
            var activeOrder = _context.Orders
                .Where(o => o.TableID == tableId && o.Status != "Kết thúc")
                .FirstOrDefault();

            if (activeOrder != null)
            {
                // Nếu bàn này đã có khách khác → báo lỗi
                Console.WriteLine($"Table {tableId} has customer {activeOrder.CustomerID}, but new customer trying to access");
                TempData["Error"] = "Bàn này đã có khách. Vui lòng liên hệ nhân viên để được hỗ trợ.";
                return RedirectToAction("Warning");
            }

            Console.WriteLine($"Table {tableId} is available for new customer");
            return View();
        }

        public IActionResult AboutUs()
        {
            return View();
        }

        public IActionResult Warning()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SaveCustomerInfo([FromBody] Customer customer)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest("Dữ liệu không hợp lệ.");
            }

            var tableId = HttpContext.Session.GetInt32("TableID");
            if (tableId == null)
            {
                return BadRequest("Không có thông tin bàn.");
            }

            Console.WriteLine($"SaveCustomerInfo called for table {tableId}, customer: {customer.FullName}");

            // Lấy session ID của bàn này
            var tableSessionKey = $"Table_{tableId}_Session";
            var tableSessionId = HttpContext.Session.GetString(tableSessionKey);
            
            if (string.IsNullOrEmpty(tableSessionId))
            {
                return BadRequest("Session không hợp lệ. Vui lòng refresh trang.");
            }

            // Kiểm tra xem bàn này đã có khách khác chưa
            var existingOrder = await _context.Orders
                .Where(o => o.TableID == tableId && o.Status != "Kết thúc")
                .FirstOrDefaultAsync();

            if (existingOrder != null)
            {
                Console.WriteLine($"Table {tableId} already has order {existingOrder.OrderID}");
                return BadRequest("Bàn này đã có khách. Vui lòng liên hệ nhân viên.");
            }

            // Kiểm tra xem đã có customerId trong session của bàn này chưa
            var sessionCustomerId = HttpContext.Session.GetInt32($"Session_{tableSessionId}_CustomerID");
            if (sessionCustomerId != null)
            {
                Console.WriteLine($"Session already has customer {sessionCustomerId}");
                return BadRequest("Đã có thông tin khách hàng. Vui lòng refresh trang.");
            }

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            // Lưu thông tin customer vào session của bàn này
            HttpContext.Session.SetInt32($"Session_{tableSessionId}_CustomerID", customer.CustomerID);
            HttpContext.Session.SetString($"Session_{tableSessionId}_CustomerName", customer.FullName);
            
            // Cũng lưu vào session chung để tương thích
            HttpContext.Session.SetInt32("CustomerID", customer.CustomerID);
            HttpContext.Session.SetString("CustomerName", customer.FullName);

            Console.WriteLine($"Customer {customer.CustomerID} saved for table {tableId} with session {tableSessionId}");

            return Ok();
        }


        public async Task<IActionResult> Menu()
        {
            var tableId = HttpContext.Session.GetInt32("TableID");
            if (tableId == null)
            {
                // Chưa có thông tin bàn → chuyển về trang Dashboard
                return RedirectToAction("Dashboard", new { tableId = 0 });
            }

            // Lấy session ID của bàn này
            var tableSessionKey = $"Table_{tableId}_Session";
            var tableSessionId = HttpContext.Session.GetString(tableSessionKey);
            
            if (string.IsNullOrEmpty(tableSessionId))
            {
                // Session không hợp lệ → chuyển về Dashboard
                return RedirectToAction("Dashboard", new { tableId });
            }

            // Lấy customer ID từ session của bàn này
            var customerId = HttpContext.Session.GetInt32($"Session_{tableSessionId}_CustomerID");
            if (customerId == null)
            {
                // Chưa có thông tin khách → chuyển về Dashboard để nhập thông tin
                return RedirectToAction("Dashboard", new { tableId });
            }

            // Kiểm tra xem bàn này có đơn hàng của khách khác không
            var otherOrder = await _context.Orders
                .Where(o => o.TableID == tableId && o.CustomerID != customerId && o.Status != "Kết thúc")
                .FirstOrDefaultAsync();

            if (otherOrder != null)
            {
                // Nếu bàn này có đơn hàng của khách khác → reset session và chuyển về Dashboard
                HttpContext.Session.Remove($"Session_{tableSessionId}_CustomerID");
                HttpContext.Session.Remove($"Session_{tableSessionId}_CustomerName");
                HttpContext.Session.Remove("CustomerID");
                HttpContext.Session.Remove("CustomerName");

                TempData["Error"] = "Bàn này đã có khách khác. Vui lòng liên hệ nhân viên.";
                return RedirectToAction("Dashboard", new { tableId });
            }

            var model = new MenuViewModel
            {
                Categories = await _context.Categories.ToListAsync(),
                MenuItems = await _context.MenuItems
                    .Where(m => m.IsAvailable)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveOrder([FromBody] OrderViewModel model)
        {
            var tableId = HttpContext.Session.GetInt32("TableID");
            if (tableId == null)
                return BadRequest("Không có thông tin bàn");

            // Lấy session ID của bàn này
            var tableSessionKey = $"Table_{tableId}_Session";
            var tableSessionId = HttpContext.Session.GetString(tableSessionKey);
            
            if (string.IsNullOrEmpty(tableSessionId))
            {
                return BadRequest("Session không hợp lệ. Vui lòng refresh trang.");
            }

            // Lấy customer ID từ session của bàn này
            var customerId = HttpContext.Session.GetInt32($"Session_{tableSessionId}_CustomerID");
            if (customerId == null)
                return BadRequest("Không có thông tin khách hàng");

            // ✅ Kiểm tra khách có đơn nào chưa kết thúc không
            var order = await _context.Orders
                .Where(o => o.CustomerID == customerId.Value && o.Status != "Kết thúc")
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            // Nếu chưa có → tạo đơn mới
            if (order == null)
            {
                order = new Order
                {
                    CustomerID = customerId.Value,
                    TableID = model.TableID,
                    CreatedAt = DateTime.Now,
                    Status = "Chờ xác nhận món"
                };
                _context.Orders.Add(order);
                await _context.SaveChangesAsync();
            }

            // Thêm từng món
            foreach (var item in model.Items)
            {
                var orderItem = new OrderItem
                {
                    OrderID = order.OrderID,
                    MenuItemID = item.MenuItemID,
                    Quantity = item.Quantity,
                    Price = item.Price,
                    Status = "Chưa làm",             // ← thêm dòng này
                    Note = item.Note ?? ""
                };
                _context.OrderItems.Add(orderItem);
            }

            await _context.SaveChangesAsync();

            // Truy xuất thông tin table và customer để gửi lên cho nhân viên
            var table = await _context.Tables.FirstOrDefaultAsync(t => t.TableID == order.TableID);
            if (table != null && table.Status == "Bàn trống")
            {
                table.Status = "Bàn có khách";
                //_context.SaveChanges();
            }
            await _context.SaveChangesAsync();

            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.CustomerID == customerId);
            if (table != null && customer != null)
            {
                await _orderHubContext.Clients.All.SendAsync("ReceiveNewOrder", new
                {
                    TableNumber = table.TableNumber,
                    CustomerName = customer.FullName,
                    Phone = customer.PhoneNumber,
                    Email = customer.Email,
                    CreatedAt = order.CreatedAt.ToString("HH:mm dd/MM/yyyy"),
                    ExpectedEndTime = order.CreatedAt.AddMinutes(45).ToString("HH:mm"),
                    OrderId = order.OrderID
                });
            }

            return Ok(new { success = true, orderId = order.OrderID });
        }

        public async Task<IActionResult> OrderRecord()
        {
            var tableId = HttpContext.Session.GetInt32("TableID");
            if (tableId == null)
                return RedirectToAction("Dashboard", new { tableId = 0 });

            // Lấy session ID của bàn này
            var tableSessionKey = $"Table_{tableId}_Session";
            var tableSessionId = HttpContext.Session.GetString(tableSessionKey);
            
            if (string.IsNullOrEmpty(tableSessionId))
            {
                return RedirectToAction("Dashboard", new { tableId });
            }

            // Lấy customer ID từ session của bàn này
            var customerId = HttpContext.Session.GetInt32($"Session_{tableSessionId}_CustomerID");
            
            // ✅ Nếu không có customerId trong session, thử tìm customer từ đơn hàng gần nhất của bàn này
            if (customerId == null)
            {
                var recentOrder = await _context.Orders
                    .Where(o => o.TableID == tableId)
                    .OrderByDescending(o => o.CreatedAt)
                    .FirstOrDefaultAsync();
                
                if (recentOrder != null)
                {
                    // Khôi phục thông tin customer vào session
                    customerId = recentOrder.CustomerID;
                    var customer = await _context.Customers.FindAsync(customerId);
                    
                    if (customer != null)
                    {
                        HttpContext.Session.SetInt32($"Session_{tableSessionId}_CustomerID", customerId.Value);
                        HttpContext.Session.SetString($"Session_{tableSessionId}_CustomerName", customer.FullName);
                        HttpContext.Session.SetInt32("CustomerID", customerId.Value);
                        HttpContext.Session.SetString("CustomerName", customer.FullName);
                        
                        Console.WriteLine($"Restored customer {customerId} for table {tableId} from recent order");
                    }
                }
                else
                {
                    // Không có đơn hàng nào → chuyển về Dashboard
                    return RedirectToAction("Dashboard", new { tableId });
                }
            }

            var orders = _context.Orders
                .Include(o => o.Table)
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.MenuItem)
                .Where(o => o.CustomerID == customerId)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();

            return View(orders);
        }

        public IActionResult OnlinePayment()
        {
            return View();
        }

        public async Task<IActionResult> OnlinePaymentWithData()
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId == null)
                return RedirectToAction("Menu");

            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .Where(o => o.CustomerID == customerId && o.Status != "Kết thúc")
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            if (!orders.Any())
            {
                ViewBag.Message = "Không có đơn hàng nào để thanh toán.";
                return View(null);
            }

            var viewModel = new OnlinePaymentViewModel
            {
                OrderIDs = orders.Select(o => o.OrderID).ToList(),
                AllOrderItems = orders.SelectMany(o => o.OrderItems).ToList(),
                TotalAmount = orders.Sum(o => o.OrderItems.Sum(i => i.Quantity * i.Price))
            };

            return View(viewModel);
        }

        public string GenerateOTP()
        {
            var rng = new Random();
            return rng.Next(100000, 999999).ToString(); 
        }

        public async Task SendOtpEmail(string email, string otp)
        {
            var subject = "Mã xác nhận thanh toán";
            var body = $"Mã OTP của bạn là: {otp}. Mã này có hiệu lực trong 5 phút.";

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("BA ANH EM", "hadat910@gmail.com"));
            message.To.Add(new MailboxAddress("", email));
            message.Subject = "Mã OTP";
            message.Body = new TextPart("plain") { Text = body };

            using var client = new MailKit.Net.Smtp.SmtpClient(); 

            await client.ConnectAsync("smtp.gmail.com", 587, false);
            await client.AuthenticateAsync("hadat910@gmail.com", "pqoi qqqt qgtv qdbf");
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }

        public async Task<IActionResult> RequestOTP()
        {
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            if (customerId == null)
                return RedirectToAction("Menu");

            var customer = await _context.Customers.FindAsync(customerId);
            if (customer == null)
                return RedirectToAction("Menu");

            var otp = GenerateOTP();
            HttpContext.Session.SetString("OTP", otp);
            HttpContext.Session.SetString("OTP_Expire", DateTime.Now.AddMinutes(5).ToString());

            await SendOtpEmail(customer.Email, otp);

            return RedirectToAction("EnterOTP");
        }
        public IActionResult EnterOTP(bool success = false, int orderId = 0)
        {
            if (success)
            {
                ViewBag.LastOrderID = orderId;
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmOTP(string otp)
        {
            var sessionOtp = HttpContext.Session.GetString("OTP");
            var expireStr = HttpContext.Session.GetString("OTP_Expire");

            if (string.IsNullOrEmpty(sessionOtp) || string.IsNullOrEmpty(expireStr))
            {
                TempData["Error"] = "OTP không tồn tại hoặc đã hết hạn.";
                return RedirectToAction("EnterOTP");
            }

            var expireTime = DateTime.Parse(expireStr);
            if (DateTime.Now > expireTime)
            {
                TempData["Error"] = "Mã OTP đã hết hạn.";
                return RedirectToAction("EnterOTP");
            }

            if (otp != sessionOtp)
            {
                TempData["Error"] = "Mã OTP không đúng.";
                return RedirectToAction("EnterOTP");
            }

            // ✅ OTP hợp lệ, tìm đơn mới nhất
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            var recentOrder = _context.Orders
                .Where(o => o.CustomerID == customerId && o.Status != "Kết thúc")
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefault();

            if (recentOrder != null)
            {
                recentOrder.Status = "Kết thúc"; // hoặc "Đã thanh toán"
                await _context.SaveChangesAsync();
            }

            int recentOrderId = recentOrder?.OrderID ?? 0;

            return RedirectToAction("EnterOTP", new { success = "true", orderId = recentOrderId });
        }


        [HttpPost]
        public async Task<IActionResult> SubmitRating(int orderId, int rating, string comment)
        {
            var tableId = HttpContext.Session.GetInt32("TableID");
            if (tableId == null)
                return RedirectToAction("Dashboard", new { tableId = 0 });

            // Lấy session ID của bàn này
            var tableSessionKey = $"Table_{tableId}_Session";
            var tableSessionId = HttpContext.Session.GetString(tableSessionKey);
            
            if (string.IsNullOrEmpty(tableSessionId))
            {
                return RedirectToAction("Dashboard", new { tableId });
            }

            // Lấy customer ID từ session của bàn này
            var customerId = HttpContext.Session.GetInt32($"Session_{tableSessionId}_CustomerID");
            if (customerId == null)
                return RedirectToAction("Dashboard", new { tableId });

            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderID == orderId && o.CustomerID == customerId);
            if (order == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng để đánh giá.";
                return RedirectToAction("Dashboard", new { tableId });
            }

            var evaluate = new Evaluate
            {
                OrderID = orderId,
                Rating = rating,
                EvaluateMessage = comment,
                CreatedAt = DateTime.Now
            };

            _context.Evaluate.Add(evaluate);

            order.Status = "Kết thúc";
            await _context.SaveChangesAsync();

            // ❌ Xóa toàn bộ thông tin KH khỏi session của bàn này
            HttpContext.Session.Remove($"Session_{tableSessionId}_CustomerID");
            HttpContext.Session.Remove($"Session_{tableSessionId}_CustomerName");
            HttpContext.Session.Remove("CustomerID");
            HttpContext.Session.Remove("CustomerName");
            
            // ✅ Trả bàn về trạng thái "Bàn trống"
            var table = await _context.Tables.FindAsync(tableId);
            if (table != null)
            {
                table.Status = "Bàn trống";
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("EndOrder"); // hoặc sang trang trắng đánh giá thành công
        }


        public async Task<IActionResult> DishStatus()
        {
            var tableId = HttpContext.Session.GetInt32("TableID");
            if (tableId == null)
                return RedirectToAction("Dashboard", new { tableId = 0 });

            // Lấy session ID của bàn này
            var tableSessionKey = $"Table_{tableId}_Session";
            var tableSessionId = HttpContext.Session.GetString(tableSessionKey);
            
            if (string.IsNullOrEmpty(tableSessionId))
            {
                return RedirectToAction("Dashboard", new { tableId });
            }

            // Lấy customer ID từ session của bàn này
            var customerId = HttpContext.Session.GetInt32($"Session_{tableSessionId}_CustomerID");
            
            // ✅ Nếu không có customerId trong session, thử tìm customer từ đơn hàng gần nhất của bàn này
            if (customerId == null)
            {
                var recentOrder = await _context.Orders
                    .Where(o => o.TableID == tableId)
                    .OrderByDescending(o => o.CreatedAt)
                    .FirstOrDefaultAsync();
                
                if (recentOrder != null)
                {
                    // Khôi phục thông tin customer vào session
                    customerId = recentOrder.CustomerID;
                    var customer = await _context.Customers.FindAsync(customerId);
                    
                    if (customer != null)
                    {
                        HttpContext.Session.SetInt32($"Session_{tableSessionId}_CustomerID", customerId.Value);
                        HttpContext.Session.SetString($"Session_{tableSessionId}_CustomerName", customer.FullName);
                        HttpContext.Session.SetInt32("CustomerID", customerId.Value);
                        HttpContext.Session.SetString("CustomerName", customer.FullName);
                        
                        Console.WriteLine($"Restored customer {customerId} for table {tableId} from recent order");
                    }
                }
                else
                {
                    // Không có đơn hàng nào → chuyển về Dashboard
                    return RedirectToAction("Dashboard", new { tableId });
                }
            }

            var orders = await _context.Orders
                .Include(o => o.Table)
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .Where(o => o.CustomerID == customerId && o.Status != "Kết thúc")
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return View(orders);
        }

        public async Task<IActionResult> CustomerEvaluate()
        {
            var evaluations = await _context.Evaluate
        .Include(e => e.Order)
            .ThenInclude(o => o.Customer)
        .OrderByDescending(e => e.CreatedAt)
        .ToListAsync();

            return View(evaluations);
        }

        public IActionResult EndOrder()
        {
            return View();
        }

        public IActionResult EndOrder1()
        {
            return View();
        }

        [HttpGet]
        public IActionResult CheckSession()
        {
            var tableId = HttpContext.Session.GetInt32("TableID");
            var customerId = HttpContext.Session.GetInt32("CustomerID");
            var customerName = HttpContext.Session.GetString("CustomerName");

            // Lấy thông tin session riêng biệt cho bàn
            var tableSessionKey = $"Table_{tableId}_Session";
            var tableSessionId = HttpContext.Session.GetString(tableSessionKey);
            var sessionCustomerId = tableId != null ? HttpContext.Session.GetInt32($"Session_{tableSessionId}_CustomerID") : null;
            var sessionCustomerName = tableId != null ? HttpContext.Session.GetString($"Session_{tableSessionId}_CustomerName") : null;

            Console.WriteLine($"CheckSession - TableID: {tableId}, CustomerID: {customerId}, CustomerName: {customerName}");
            Console.WriteLine($"Table Session - SessionID: {tableSessionId}, CustomerID: {sessionCustomerId}, CustomerName: {sessionCustomerName}");

            var sessionInfo = new
            {
                TableID = tableId,
                CustomerID = customerId,
                CustomerName = customerName,
                SessionID = HttpContext.Session.Id,
                SessionKeys = HttpContext.Session.Keys.ToList(),
                SessionCreated = HttpContext.Session.GetString("SessionCreated"),
                // Thông tin session riêng biệt cho bàn
                TableSessionID = tableSessionId,
                TableSessionCustomerID = sessionCustomerId,
                TableSessionCustomerName = sessionCustomerName,
                TableSessionKey = tableSessionKey
            };

            return Json(sessionInfo);
        }

        [HttpGet]
        public IActionResult CreateNewSession(int tableId)
        {
            // Tạo session mới cho bàn này
            var tableSessionKey = $"Table_{tableId}_Session";
            var newSessionId = $"session_{tableId}_{DateTime.Now.Ticks}";
            
            // Xóa session cũ nếu có
            var oldSessionId = HttpContext.Session.GetString(tableSessionKey);
            if (!string.IsNullOrEmpty(oldSessionId))
            {
                HttpContext.Session.Remove($"Session_{oldSessionId}_CustomerID");
                HttpContext.Session.Remove($"Session_{oldSessionId}_CustomerName");
                HttpContext.Session.Remove($"Session_{oldSessionId}_TableID");
                HttpContext.Session.Remove($"Session_{oldSessionId}_Created");
            }
            
            // Tạo session mới
            HttpContext.Session.SetString(tableSessionKey, newSessionId);
            HttpContext.Session.SetString($"Session_{newSessionId}_TableID", tableId.ToString());
            HttpContext.Session.SetString($"Session_{newSessionId}_Created", DateTime.Now.ToString());
            HttpContext.Session.SetInt32("TableID", tableId);
            
            // Xóa thông tin customer cũ
            HttpContext.Session.Remove("CustomerID");
            HttpContext.Session.Remove("CustomerName");
            
            Console.WriteLine($"Created new session {newSessionId} for table {tableId}, SessionID: {HttpContext.Session.Id}");
            
            return Json(new { 
                success = true, 
                message = "Đã tạo session mới cho bàn " + tableId,
                sessionId = HttpContext.Session.Id,
                tableSessionId = newSessionId,
                tableSessionKey = tableSessionKey
            });
        }

        public async Task<IActionResult> ClearSessionAndRedirect()
        {
            var tableId = HttpContext.Session.GetInt32("TableID");
            if (tableId != null)
            {
                // Lấy session ID của bàn này
                var tableSessionKey = $"Table_{tableId}_Session";
                var tableSessionId = HttpContext.Session.GetString(tableSessionKey);
                
                if (!string.IsNullOrEmpty(tableSessionId))
                {
                    // Xóa session của bàn này
                    HttpContext.Session.Remove($"Session_{tableSessionId}_CustomerID");
                    HttpContext.Session.Remove($"Session_{tableSessionId}_CustomerName");
                    HttpContext.Session.Remove($"Session_{tableSessionId}_TableID");
                    HttpContext.Session.Remove($"Session_{tableSessionId}_Created");
                    HttpContext.Session.Remove(tableSessionKey);
                }
                
                // Xóa session chung
                var customerId = HttpContext.Session.GetInt32("CustomerID");
                if (customerId != null)
                {
                    // Tìm đơn hàng gần nhất của khách
                    var lastOrder = await _context.Orders
                        .Where(o => o.CustomerID == customerId)
                        .OrderByDescending(o => o.CreatedAt)
                        .FirstOrDefaultAsync();

                    if (lastOrder != null)
                    {
                        var table = await _context.Tables.FindAsync(lastOrder.TableID);
                        if (table != null)
                        {
                            table.Status = "Bàn trống";
                        }
                    }
                }
            }

            // Xóa session chung
            HttpContext.Session.Remove("CustomerID");
            HttpContext.Session.Remove("CustomerName");

            await _context.SaveChangesAsync();
            return RedirectToAction("EndOrder1");
        }
    }
}
