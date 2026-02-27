using System.ComponentModel.DataAnnotations;

namespace abc.Models
{
    public class UserEditViewModel
    {
        public int UserID { get; set; }

        [Required(ErrorMessage = "Tên đăng nhập là bắt buộc")]
        [StringLength(50, ErrorMessage = "Tên đăng nhập không được quá 50 ký tự")]
        public string Username { get; set; }

        [StringLength(100, ErrorMessage = "Họ tên không được quá 100 ký tự")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Vai trò là bắt buộc")]
        [StringLength(20, ErrorMessage = "Vai trò không được quá 20 ký tự")]
        public string Role { get; set; }

        [StringLength(50, ErrorMessage = "Mật khẩu không được quá 50 ký tự")]
        public string Password { get; set; }

        [StringLength(50, ErrorMessage = "Mật khẩu xác nhận không được quá 50 ký tự")]
        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string ConfirmPassword { get; set; }

        [StringLength(50, ErrorMessage = "Mật khẩu hiện tại không được quá 50 ký tự")]
        public string CurrentPassword { get; set; }
    }
}
