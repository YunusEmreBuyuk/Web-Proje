using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels
{
    public class GirisViewModel
    {
        [Required(ErrorMessage = "E-posta boş bırakılamaz")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Şifre boş bırakılamaz")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Sifre { get; set; } = "";

        [Display(Name = "Beni hatırla")]
        public bool BeniHatirla { get; set; }
    }
}
