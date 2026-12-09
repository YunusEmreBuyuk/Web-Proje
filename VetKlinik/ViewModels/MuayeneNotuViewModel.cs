using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels
{
    public class MuayeneNotuViewModel
    {
        public int RandevuId { get; set; }

        [Required(ErrorMessage = "Muayene notu boş bırakılamaz")]
        [StringLength(1000, ErrorMessage = "Not en fazla 1000 karakter olabilir")]
        [Display(Name = "Muayene Notu")]
        public string MuayeneNotu { get; set; } = "";
    }
}
