using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels
{
    // admin randevuyu baska bir veterinere / tarihe / saate tasirken
    public class RandevuDuzenleViewModel
    {
        public int RandevuId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir veteriner seçin")]
        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Tarih seçilmelidir")]
        [DataType(DataType.Date)]
        [Display(Name = "Tarih")]
        public DateTime Tarih { get; set; }

        [Required(ErrorMessage = "Saat seçilmelidir")]
        [DataType(DataType.Time)]
        [Display(Name = "Saat")]
        public TimeSpan Saat { get; set; }
    }
}
