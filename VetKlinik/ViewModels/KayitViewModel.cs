using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels
{
    public class KayitViewModel
    {
        [Required(ErrorMessage = "Ad soyad boş bırakılamaz")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = "";

        [Required(ErrorMessage = "E-posta boş bırakılamaz")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = "";

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz")]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [Required(ErrorMessage = "Şifre boş bırakılamaz")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Sifre { get; set; } = "";

        [Required(ErrorMessage = "Şifre tekrarı boş bırakılamaz")]
        [Compare("Sifre", ErrorMessage = "Şifreler aynı değil")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre (Tekrar)")]
        public string SifreTekrar { get; set; } = "";
    }
}
