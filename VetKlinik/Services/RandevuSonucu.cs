using VetKlinik.Models;

namespace VetKlinik.Services
{
    // servisin dondurdugu sonuc: basarili mi, degilse neden
    public class RandevuSonucu
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = "";
        public Randevu? Randevu { get; set; }

        public static RandevuSonucu Hata(string mesaj)
        {
            return new RandevuSonucu { Basarili = false, Mesaj = mesaj };
        }

        public static RandevuSonucu Tamam(string mesaj, Randevu? randevu = null)
        {
            return new RandevuSonucu { Basarili = true, Mesaj = mesaj, Randevu = randevu };
        }
    }

    // bos randevu saati
    public class UygunSaat
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdi { get; set; } = "";
        public string Saat { get; set; } = ""; // "10:15" gibi
    }
}
