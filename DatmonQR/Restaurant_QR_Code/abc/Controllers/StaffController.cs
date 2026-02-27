using abc.Data;
using abc.Hubs;
using abc.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Restaurant_QR_Code.Controllers
{
    public class StaffController : Controller
    {

        private readonly DatmonQRDbContext _context;
        //private readonly IHubContext<TableHub> _hubContext;
        private readonly IHubContext<OrderHub> _hubContext;

        public StaffController(DatmonQRDbContext context, IHubContext<OrderHub> hubContext, IHubContext<TableHub> hubContext1)
        {
            _context = context;
            _hubContext = hubContext;
            //_hubContext1 = hubContext1;
        }
            

        public class ComplaintStatusUpdateModel
        {
            public int ComplaintID { get; set; }
            public string Status { get; set; }
        }

        public async Task<IActionResult> Orders(string status = "Tất cả")
        {
            // ✅ Kiểm tra phân quyền - chỉ nhân viên mới được truy cập
            //var userRole = HttpContext.Session.GetString("Role");
            //if (userRole != "Nhân viên")
            //{
            //    return RedirectToAction("Login", "Auth");
            //}

            var ordersQuery = _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Table)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .AsQueryable();

            if (status != "Tất cả")
            {
                ordersQuery = ordersQuery.Where(o => o.Status == status);
            }

            var orders = await ordersQuery.OrderByDescending(o => o.CreatedAt).ToListAsync();
            ViewBag.CurrentStatus = status;

            return View(orders);
        }


        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)                 
                .Include(o => o.Table)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null) return NotFound();

            // Gửi danh sách món ăn để thêm mới
            ViewBag.AllMenuItems = await _context.MenuItems.Where(m => m.IsAvailable).ToListAsync();

            return View(order);
        }

        public async Task<IActionResult> EditOrder(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null) return NotFound();

            var allMenuItems = await _context.MenuItems.Where(m => m.IsAvailable).ToListAsync();

            var viewModel = new EditOrderViewModel
            {
                Order = order,
                AllMenuItems = allMenuItems
            };

            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteOrderItem(int orderItemID, int orderID)
        {
            var item = await _context.OrderItems.FindAsync(orderItemID);
            if (item != null)
            {
                _context.OrderItems.Remove(item);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("OrderDetails", new { id = orderID });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity([FromBody] UpdateQuantityRequest request)
        {
            var orderItem = await _context.OrderItems.FindAsync(request.OrderItemID);
            if (orderItem == null)
                return NotFound();

            orderItem.Quantity = request.Quantity;
            await _context.SaveChangesAsync();

            return Ok();
        }

        public class UpdateQuantityRequest
        {
            public int OrderItemID { get; set; }
            public int Quantity { get; set; }
        }
        [HttpPost]
        public async Task<IActionResult> AddItemToOrder(int orderID, int menuItemID, int quantity)
        {
            // Kiểm tra xem món đã có trong đơn chưa
            var existingItem = await _context.OrderItems
                .FirstOrDefaultAsync(oi => oi.OrderID == orderID && oi.MenuItemID == menuItemID);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                var price = await _context.MenuItems
                    .Where(m => m.MenuItemID == menuItemID)
                    .Select(m => m.Price)
                    .FirstOrDefaultAsync();

                var newItem = new OrderItem
                {
                    OrderID = orderID,
                    MenuItemID = menuItemID,
                    Quantity = quantity,
                    Price = price,
                    Status = "Chưa làm"
                };

                _context.OrderItems.Add(newItem);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("OrderDetails", new { id = orderID });
        }
        [HttpPost]
        public async Task<IActionResult> UpdateNote([FromBody] UpdateNoteRequest request)
        {
            var orderItem = await _context.OrderItems.FindAsync(request.OrderItemID);
            if (orderItem == null)
                return NotFound();

            orderItem.Note = request.Note;
            await _context.SaveChangesAsync();

            return Ok();
        }

        public class UpdateNoteRequest
        {
            public int OrderItemID { get; set; }
            public string Note { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmOrder(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("Orders");
            }

            order.Status = "Đã xác nhận món";
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đơn hàng đã được xác nhận.";
            return RedirectToAction("OrderDetails", new { id = order.OrderID });
        }

        [HttpPost]
        public async Task<IActionResult> FinalizeOrder(int orderID)
        {
            var order = _context.Orders
                .Include(o => o.Table)
                .Include(o => o.Customer)
                .FirstOrDefault(o => o.OrderID == orderID);

            if (order == null)
                return NotFound();

            // Cập nhật trạng thái đơn hàng
            order.Status = "Kết thúc";
            order.EndedAt = DateTime.Now;

            // Cập nhật trạng thái bàn
            var table = order.Table;
            if (table != null)
            {
                table.Status = "Bàn trống";
            }

            // (Tùy chọn) Nếu bạn lưu khách vào bàn: có thể xóa quan hệ, nhưng thường thì không cần vì Customer chỉ gắn với Order.

            await _context.SaveChangesAsync();

            await _hubContext.Clients.Group($"table_{order.TableID}")
            .SendAsync("OrderFinished");

            TempData["SuccessMessage"] = "✅ Đơn hàng đã hoàn tất và bàn đã được giải phóng.";

            return RedirectToAction("Orders"); // Hoặc quay về danh sách đơn hàng
        }

        [HttpPost]
        public IActionResult ProcessPaymentAndPrint(int OrderID, string Method, string Status)
        {
            var order = _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefault(o => o.OrderID == OrderID);

            if (order == null)
                return NotFound();

            var total = order.OrderItems.Sum(i => i.Quantity * i.MenuItem.Price);

            var payment = new Payment
            {
                OrderID = OrderID,
                Amount = total,
                Method = Method,
                Status = Status,
                CreatedAt = DateTime.Now
            };

            _context.Payments.Add(payment);
            _context.SaveChanges();

            // Chuyển sang trang in hóa đơn
            return RedirectToAction("PrintInvoice", new { orderId = OrderID });
        }

        public IActionResult PrintInvoice(int orderId)
        {
            var order = _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefault(o => o.OrderID == orderId);

            if (order == null)
                return NotFound();

            return View("PrintInvoice", order);
        }

        public IActionResult ManageTable()
        {
            var tables = _context.Tables
            .Include(t => t.Orders)
                .ThenInclude(o => o.Customer)
            .Include(t => t.Orders)
            .ToList();

            return View(tables);
        }

        [HttpPost]
        public IActionResult UpdateTableStatus(int tableId, string status)
        {
            var table = _context.Tables.Find(tableId);
            if (table != null && (status == "Bàn trống" || status == "Bàn đặt trước"))
            {
                table.Status = status;
                _context.SaveChanges();
            }

            return RedirectToAction("ManageTable");
        }

        [HttpPost]
        public IActionResult ShowTransferForm(int fromTableId)
        {
            var emptyTables = _context.Tables
                .Where(t => t.Status == "Bàn trống")
                .ToList();

            ViewBag.FromTableId = fromTableId;
            ViewBag.AvailableTables = emptyTables;

            return View("TransferTable");
        }

        [HttpPost]
        public IActionResult TransferTable(int fromTableId, int toTableId)
        {
            var fromTable = _context.Tables
                .Include(t => t.Orders)
                    .ThenInclude(o => o.Customer)
                .FirstOrDefault(t => t.TableID == fromTableId);

            var toTable = _context.Tables.FirstOrDefault(t => t.TableID == toTableId);

            if (fromTable != null && toTable != null && toTable.Status == "Bàn trống")
            {
                var activeOrder = fromTable.Orders.FirstOrDefault(o => o.Status != "Kết thúc");
                if (activeOrder != null)
                {
                    activeOrder.TableID = toTableId;
                    fromTable.Status = "Bàn trống";
                    toTable.Status = "Bàn có khách";
                    _context.SaveChanges();

                    var customerId = activeOrder.CustomerID;
                    var currentCustomerId = HttpContext.Session.GetInt32("CustomerID");
                    if (currentCustomerId != null && currentCustomerId == customerId)
                    {
                        HttpContext.Session.SetInt32("TableID", toTableId);
                    }
                }
            }

            return RedirectToAction("ManageTable");
        }

        [HttpGet]
        public IActionResult GetAvailableTables()
        {
            var tables = _context.Tables
                .Where(t => t.Status == "Bàn trống")
                .Select(t => new { t.TableID, t.TableNumber })
                .ToList();

            return Json(tables);
        }

        [HttpPost]
        public IActionResult AddTable(int tableId, string tableNumber, string qrCodeUrl)
        {
            if (string.IsNullOrWhiteSpace(tableNumber))
                return RedirectToAction("ManageTable");

            var newTable = new Table
            {
                TableID = tableId,
                TableNumber = tableNumber,
                QRCodeUrl = qrCodeUrl,
                Status = "Bàn trống"
            };

            _context.Tables.Add(newTable);
            _context.SaveChanges();

            return RedirectToAction("ManageTable");
        }

        [HttpPost]
        public IActionResult DeleteTable(int id)
        {
            var table = _context.Tables
                .Include(t => t.Orders)
                .FirstOrDefault(t => t.TableID == id);

            if (table == null || table.Status != "Bàn trống")
                return RedirectToAction("ManageTable");

            _context.Tables.Remove(table);
            _context.SaveChanges();

            return RedirectToAction("ManageTable");
        }

        public IActionResult ViewDishStatus()
        {
            var orders = _context.Orders
                .Where(o => o.Status == "Chờ xác nhận món" || o.Status == "Đã xác nhận món")
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.MenuItem)
                .Include(o => o.Table)
                .Include(o => o.Customer)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();

            return View(orders);
        }
    }
}
