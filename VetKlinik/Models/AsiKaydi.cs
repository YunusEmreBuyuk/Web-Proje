using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Aşı adı boş bırakılamaz")]
        [StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = "";

        [Required(ErrorMessage = "Yapıldığı tarih girilmelidir")]
        [Display(Name = "Yapıldığı Tarih")]
        [DataType(DataType.Date)]
        public DateTime YapildigiTarih { get; set; }

        // tek dozluk asilarda bos kalabilir
        [Display(Name = "Sonraki Doz Tarihi")]
        [DataType(DataType.Date)]
        public DateTime? SonrakiDozTarihi { get; set; }

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }
    }
}
