using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models
{
    // identity'nin hazir kullanici sinifina ad soyad ekledik
    public class Kullanici : IdentityUser
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = "";

        // uyenin evcil hayvanlari
        public List<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
    }
}
