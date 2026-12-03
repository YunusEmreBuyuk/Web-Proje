using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Klinik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı boş bırakılamaz")]
        [StringLength(100)]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = "";

        [StringLength(250)]
        public string? Adres { get; set; }

        [StringLength(20)]
        public string? Telefon { get; set; }

        [Required(ErrorMessage = "Açılış saati girilmelidir")]
        [Display(Name = "Açılış Saati")]
        [DataType(DataType.Time)]
        public TimeSpan AcilisSaati { get; set; }

        [Required(ErrorMessage = "Kapanış saati girilmelidir")]
        [Display(Name = "Kapanış Saati")]
        [DataType(DataType.Time)]
        public TimeSpan KapanisSaati { get; set; }

        public List<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
        public List<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}
