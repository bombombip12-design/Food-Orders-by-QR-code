using System.ComponentModel.DataAnnotations;

namespace abc.Models
{
    public class UserCreateViewModel
    {
        [Required(ErrorMessage = "Tên đăng nhập là bắt buộc")]
        [StringLength(50, ErrorMessage = "Tên đăng nhập không được quá 50 ký tự")]
        public string Username { get; set; }

        [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
        [StringLength(50, ErrorMessage = "Mật khẩu không được quá 50 ký tự")]
        public string Password { get; set; }

        [Required(ErrorMessage = "Xác nhận mật khẩu là bắt buộc")]
        [StringLength(50, ErrorMessage = "Mật khẩu xác nhận không được quá 50 ký tự")]
        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string ConfirmPassword { get; set; }

        [StringLength(100, ErrorMessage = "Họ tên không được quá 100 ký tự")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Vai trò là bắt buộc")]
        [StringLength(20, ErrorMessage = "Vai trò không được quá 20 ký tự")]
        public string Role { get; set; }
    }
} 