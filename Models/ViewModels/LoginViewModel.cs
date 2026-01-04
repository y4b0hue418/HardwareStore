using System.ComponentModel.DataAnnotations;

namespace HardwareStore.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email или имя пользователя обязателен для заполнения")]
        [Display(Name = "Email или имя пользователя")]
        public string Login { get; set; } = string.Empty; // Изменяем с Email на Login

        [Required(ErrorMessage = "Пароль обязателен для заполнения")]
        [DataType(DataType.Password)]
        [Display(Name = "Пароль")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Запомнить меня")]
        public bool RememberMe { get; set; }
    }
}