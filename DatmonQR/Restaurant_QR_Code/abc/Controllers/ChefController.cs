using Microsoft.AspNetCore.Mvc;
using abc.Models;
using Microsoft.EntityFrameworkCore;
using abc.Data;

namespace abc.Controllers
{
    public class ChefController : Controller
    {
        private readonly DatmonQRDbContext _context;
        public ChefController(DatmonQRDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> FoodStatus()
        {
            // ✅ Kiểm tra phân quyền - chỉ nhà bếp mới được truy cập
            //var userRole = HttpContext.Session.GetString("Role");
            //if (userRole != "Nhà Bếp")
            //{
            //    return RedirectToAction("Login", "Auth");
            //}

            var items = await _context.OrderItems
                .Include(oi => oi.MenuItem)
                .Include(oi => oi.Order)
                .Select(oi => new KitchenOrderItemViewModel
                {
                    OrderID = oi.OrderID,
                    MenuItemID = oi.MenuItemID,
                    Name = oi.MenuItem.Name,
                    Quantity = oi.Quantity,
                    Note = oi.Note ?? string.Empty,
                    Status = oi.Status ?? string.Empty,
                    CreatedAt = oi.Order.CreatedAt
                })
                .OrderBy(oi => oi.CreatedAt)
                .ToListAsync();

            // Nhóm theo OrderID
            var groupedItems = items.GroupBy(oi => oi.OrderID).ToList();

            return View(groupedItems);
        }

        [HttpPost]
        public async Task<IActionResult> XacNhanHoanThanh(int menuItemId)
        {
            var orderItem = await _context.OrderItems.FirstOrDefaultAsync(oi => oi.MenuItemID == menuItemId);
            if (orderItem != null)
            {
                _context.OrderItems.Remove(orderItem);
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatTrangThai(int menuItemId, string status)
        {
            try
            {
                // Log thông tin đầu vào
                Console.WriteLine($"CapNhatTrangThai called with menuItemId: {menuItemId}, status: {status}");

                // Tìm tất cả OrderItems có MenuItemID này
                var orderItems = await _context.OrderItems
                    .Where(oi => oi.MenuItemID == menuItemId)
                    .ToListAsync();

                Console.WriteLine($"Found {orderItems.Count} order items for MenuItemID: {menuItemId}");

                if (orderItems.Any())
                {
                    // Cập nhật trạng thái cho tất cả các OrderItems này
                    foreach (var item in orderItems)
                    {
                        Console.WriteLine($"Updating OrderItem {item.OrderItemID} from status '{item.Status}' to '{status}'");
                        item.Status = status;
                    }
                    await _context.SaveChangesAsync();
                    Console.WriteLine("Database updated successfully");
                    return Json(new { success = true });
                }
                
                Console.WriteLine("No order items found");
                return Json(new { success = false, message = "Không tìm thấy món ăn cần cập nhật" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception in CapNhatTrangThai: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaDonHang(int orderId)
        {
            try
            {
                Console.WriteLine($"XoaDonHang called with orderId: {orderId}");

                // Kiểm tra xem tất cả món trong đơn hàng đã hoàn thành chưa
                var orderItems = await _context.OrderItems
                    .Where(oi => oi.OrderID == orderId)
                    .ToListAsync();

                Console.WriteLine($"Found {orderItems.Count} order items for OrderID: {orderId}");

                if (!orderItems.Any())
                {
                    Console.WriteLine("No order items found");
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng" });
                }

                // Kiểm tra xem tất cả món đã hoàn thành chưa
                var allCompleted = orderItems.All(oi => !string.IsNullOrEmpty(oi.Status) && oi.Status == "Hoàn thành");
                Console.WriteLine($"All completed: {allCompleted}");
                
                if (!allCompleted)
                {
                    Console.WriteLine("Not all items are completed");
                    return Json(new { success = false, message = "Vẫn còn món chưa hoàn thành" });
                }

                // Xóa tất cả OrderItems của đơn hàng
                _context.OrderItems.RemoveRange(orderItems);
                Console.WriteLine($"Removed {orderItems.Count} order items");

                // Xóa Order (nếu không có ràng buộc foreign key khác)
                var order = await _context.Orders.FindAsync(orderId);
                if (order != null)
                {
                    _context.Orders.Remove(order);
                    Console.WriteLine("Removed order");
                }

                await _context.SaveChangesAsync();
                Console.WriteLine("Database updated successfully");
                return Json(new { success = true, message = "Đã xóa đơn hàng thành công" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception in XoaDonHang: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> TestDatabase()
        {
            try
            {
                var orderItemsCount = await _context.OrderItems.CountAsync();
                var menuItemsCount = await _context.MenuItems.CountAsync();
                var ordersCount = await _context.Orders.CountAsync();
                
                // Lấy danh sách các đơn hàng hiện tại
                var currentOrders = await _context.Orders
                    .Select(o => new { o.OrderID, o.CreatedAt })
                    .OrderByDescending(o => o.CreatedAt)
                    .Take(10)
                    .ToListAsync();
                
                return Json(new { 
                    success = true, 
                    orderItemsCount = orderItemsCount,
                    menuItemsCount = menuItemsCount,
                    ordersCount = ordersCount,
                    currentOrders = currentOrders,
                    message = "Database connection successful"
                });
            }
            catch (Exception ex)
            {
                return Json(new { 
                    success = false, 
                    message = "Database connection failed: " + ex.Message 
                });
            }
        }
    }

    public class KitchenOrderItemViewModel
    {
        public int OrderID { get; set; }
        public int MenuItemID { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public string Note { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}