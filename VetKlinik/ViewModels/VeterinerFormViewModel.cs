using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels
{
    // veteriner ekle/duzenle formu: veteriner bilgileri + sectigi hizmetler + giris sifresi
    public class VeterinerFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad boş bırakılamaz")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = "";

        [Required(ErrorMessage = "Uzmanlık alanı girilmelidir")]
        [StringLength(200)]
        [Display(Name = "Uzmanlık Alanları")]
        public string UzmanlikAlani { get; set; } = "";

        [StringLength(20)]
        public string? Telefon { get; set; }

        // veteriner bu e-posta ile giris yapacak
        [Required(ErrorMessage = "E-posta boş bırakılamaz")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir klinik seçin")]
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }

        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SeciliHizmetler { get; set; } = new List<int>();

        // eklerken zorunlu, duzenlerken bos birakilirsa sifre degismez
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır")]
        [DataType(DataType.Password)]
        [Display(Name = "Giriş Şifresi")]
        public string? Sifre { get; set; }
    }
}
