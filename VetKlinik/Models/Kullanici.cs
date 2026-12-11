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

        // MCP istemcisinin (VS Code, MCP Inspector vb.) giris icin kullandigi anahtarin ozeti (SHA-256).
        // anahtarin kendisini saklamiyoruz, veritabani ele gecse bile anahtar okunamaz
        [StringLength(64)]
        public string? McpAnahtarHash { get; set; }

        public DateTime? McpAnahtarTarihi { get; set; }

        // uyenin evcil hayvanlari
        public List<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
    }
}
