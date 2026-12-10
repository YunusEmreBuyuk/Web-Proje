using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos
{
    public class HizmetDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = "";
        public string? Aciklama { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public int KlinikId { get; set; }
        public string? KlinikAdi { get; set; }
        public int VeterinerSayisi { get; set; }
    }

    // POST ve PUT ile gelen veri. [ApiController] gecersizse otomatik 400 donuyor
    public class HizmetKaydetDto
    {
        [Required(ErrorMessage = "Hizmet adı boş bırakılamaz")]
        [StringLength(100)]
        public string Ad { get; set; } = "";

        [StringLength(500)]
        public string? Aciklama { get; set; }

        [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır")]
        public int SureDakika { get; set; }

        [Range(0, 100000, ErrorMessage = "Geçerli bir ücret giriniz")]
        public decimal Ucret { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Klinik seçilmelidir")]
        public int KlinikId { get; set; }
    }

    // hizmet turune gore randevu sayisi ve ciro raporu
    public class HizmetCiroDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = "";
        public int RandevuSayisi { get; set; }
        public int TamamlananSayisi { get; set; }
        public int BekleyenSayisi { get; set; }
        public decimal Ciro { get; set; }
    }
}
