using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    // veterinerin hangi gun hangi saatler arasinda musait oldugu
    public class CalismaSaati
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [Required(ErrorMessage = "Başlangıç saati girilmelidir")]
        [Display(Name = "Başlangıç")]
        [DataType(DataType.Time)]
        public TimeSpan BaslangicSaati { get; set; }

        [Required(ErrorMessage = "Bitiş saati girilmelidir")]
        [Display(Name = "Bitiş")]
        [DataType(DataType.Time)]
        public TimeSpan BitisSaati { get; set; }

        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }
    }
}
