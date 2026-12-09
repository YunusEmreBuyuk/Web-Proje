using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels
{
    public class RandevuAlViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen evcil hayvanınızı seçin")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir hizmet seçin")]
        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir veteriner seçin")]
        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Tarih seçilmelidir")]
        [DataType(DataType.Date)]
        [Display(Name = "Tarih")]
        public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Saat seçilmelidir")]
        [DataType(DataType.Time)]
        [Display(Name = "Saat")]
        public TimeSpan Saat { get; set; } = new TimeSpan(10, 0, 0);
    }
}
