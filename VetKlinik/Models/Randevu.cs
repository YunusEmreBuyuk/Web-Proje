using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public enum RandevuDurumu
    {
        Bekliyor,
        Onaylandi,
        Reddedildi,
        Tamamlandi,
        IptalEdildi
    }

    public class Randevu
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tarih ve saat seçilmelidir")]
        [Display(Name = "Tarih / Saat")]
        public DateTime Tarih { get; set; }

        // hizmetin suresi ve ucreti sonradan degisirse eski randevular etkilenmesin diye burada da tutuyoruz
        [Display(Name = "Süre (dk)")]
        public int SureDakika { get; set; }

        [Display(Name = "Ücret (TL)")]
        public decimal Ucret { get; set; }

        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        // randevu tamamlaninca veterinerin girdigi not
        [StringLength(1000)]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        // randevunun bitis saati, veritabaninda tutulmuyor
        public DateTime BitisTarihi
        {
            get { return Tarih.AddMinutes(SureDakika); }
        }
    }
}
