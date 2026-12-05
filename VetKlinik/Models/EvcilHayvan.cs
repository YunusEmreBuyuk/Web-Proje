using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvanın adı boş bırakılamaz")]
        [StringLength(50)]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = "";

        [Required(ErrorMessage = "Tür seçilmelidir")]
        [StringLength(50)]
        [Display(Name = "Türü")]
        public string Tur { get; set; } = "";

        [StringLength(50)]
        [Display(Name = "Irkı")]
        public string? Irk { get; set; }

        [Required(ErrorMessage = "Doğum tarihi girilmelidir")]
        [Display(Name = "Doğum Tarihi")]
        [DataType(DataType.Date)]
        public DateTime DogumTarihi { get; set; }

        [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 arasında olmalıdır")]
        [Display(Name = "Kilo (kg)")]
        public double Kilo { get; set; }

        [Display(Name = "Fotoğraf")]
        public string? FotografYolu { get; set; }

        // hayvanin sahibi olan uye
        public string SahipId { get; set; } = "";
        public Kullanici? Sahip { get; set; }

        public List<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public List<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
