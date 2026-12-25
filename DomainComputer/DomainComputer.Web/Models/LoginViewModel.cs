using System.ComponentModel.DataAnnotations;

namespace DomainComputer.Web.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Укажите домен")]
        [Display(Name = "Домен")]
        public string Domain { get; set; } = "";

        [Required(ErrorMessage = "Укажите логин")]
        [Display(Name = "Пользователь")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Укажите пароль")]
        [DataType(DataType.Password)]
        [Display(Name = "Пароль")]
        public string Password { get; set; } = "";
    }
}
