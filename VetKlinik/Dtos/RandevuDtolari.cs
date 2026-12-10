using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.Dtos
{
    public class RandevuDto
    {
        public int Id { get; set; }
        public DateTime Tarih { get; set; }
        public DateTime BitisTarihi { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public RandevuDurumu Durum { get; set; }
        public string? HayvanAdi { get; set; }
        public string? HizmetAdi { get; set; }
        public string? VeterinerAdi { get; set; }
        public string? MuayeneNotu { get; set; }

        // entity'den dto'ya cevirme
        public static RandevuDto Olustur(Randevu r)
        {
            return new RandevuDto
            {
                Id = r.Id,
                Tarih = r.Tarih,
                BitisTarihi = r.BitisTarihi,
                SureDakika = r.SureDakika,
                Ucret = r.Ucret,
                Durum = r.Durum,
                HayvanAdi = r.EvcilHayvan?.Ad,
                HizmetAdi = r.Hizmet?.Ad,
                VeterinerAdi = r.Veteriner?.AdSoyad,
                MuayeneNotu = r.MuayeneNotu
            };
        }
    }

    public class RandevuOlusturDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçilmelidir")]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçilmelidir")]
        public int HizmetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçilmelidir")]
        public int VeterinerId { get; set; }

        // ornek: "2026-12-15T10:30"
        [Required(ErrorMessage = "Tarih ve saat girilmelidir")]
        public DateTime? Tarih { get; set; }
    }

    // hata durumunda donen basit cevap
    public class MesajDto
    {
        public string Mesaj { get; set; } = "";

        public MesajDto(string mesaj)
        {
            Mesaj = mesaj;
        }
    }
}
