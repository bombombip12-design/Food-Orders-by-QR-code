using abc.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using abc.Models;
using abc.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace abc.Controllers
{
    public class AuthController : Controller
    {
        private readonly DatmonQRDbContext _context;

        public AuthController(DatmonQRDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == username && u.Password == password);

            if (user != null)
            {
                HttpContext.Session.SetInt32("UserID", user.UserID);
                HttpContext.Session.SetString("Role", user.Role);
                HttpContext.Session.SetString("FullName", user.FullName ?? "");

                // Điều hướng theo vai trò
                if (user.Role == "Nhân viên")
                    return RedirectToAction("Orders", "Staff");
                else if (user.Role == "Nhà Bếp")
                    return RedirectToAction("FoodStatus", "Chef");
                else if (user.Role == "Quản lý")
                    return RedirectToAction("Dashboard", "Manager");
            }

            ViewBag.Error = "Sai tài khoản hoặc mật khẩu.";
            return View();
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}