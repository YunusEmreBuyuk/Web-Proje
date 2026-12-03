using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı boş bırakılamaz")]
        [StringLength(100)]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = "";

        [StringLength(500)]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        // randevu cakisma hesabinda bu sure kullanilacak
        [Required(ErrorMessage = "Süre girilmelidir")]
        [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır")]
        [Display(Name = "Süre (dk)")]
        public int SureDakika { get; set; }

        [Required(ErrorMessage = "Ücret girilmelidir")]
        [Range(0, 100000, ErrorMessage = "Geçerli bir ücret giriniz")]
        [Display(Name = "Ücret (TL)")]
        public decimal Ucret { get; set; }

        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        // bu hizmeti verebilen veterinerler (coka cok)
        public List<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}
