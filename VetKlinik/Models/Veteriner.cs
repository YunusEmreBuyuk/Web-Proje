using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad boş bırakılamaz")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = "";

        // virgulle ayrilmis yaziyoruz, ornek: "Küçük hayvan, Cerrahi"
        [Required(ErrorMessage = "Uzmanlık alanı girilmelidir")]
        [StringLength(200)]
        [Display(Name = "Uzmanlık Alanları")]
        public string UzmanlikAlani { get; set; } = "";

        [StringLength(20)]
        public string? Telefon { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz")]
        [Display(Name = "E-posta")]
        public string? Email { get; set; }

        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        // veterinerin sisteme giris yaptigi hesap
        public string? KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }

        public List<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
        public List<CalismaSaati> CalismaSaatleri { get; set; } = new List<CalismaSaati>();
        public List<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
