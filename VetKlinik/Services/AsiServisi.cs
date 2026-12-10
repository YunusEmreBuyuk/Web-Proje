using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services
{
    // asi takvimi kurallari: API ve MCP ayni yerden kullaniyor
    public class AsiServisi
    {
        private readonly VeritabaniContext _db;

        // kac gun icindeki dozlar "yaklasan" sayilsin
        public const int YaklasanGunSayisi = 30;

        public AsiServisi(VeritabaniContext db)
        {
            _db = db;
        }

        // kullanicinin gorebildigi hayvanlar:
        // admin hepsini, uye kendi hayvanlarini, veteriner kendisine randevu alinmis hayvanlari
        public IQueryable<EvcilHayvan> GorulebilirHayvanlar(string kullaniciId, bool admin, bool veteriner)
        {
            var sorgu = _db.EvcilHayvanlar.AsQueryable();

            if (admin)
            {
                return sorgu;
            }

            if (veteriner)
            {
                return sorgu.Where(e => e.SahipId == kullaniciId
                    || e.Randevular.Any(r => r.Veteriner!.KullaniciId == kullaniciId));
            }

            return sorgu.Where(e => e.SahipId == kullaniciId);
        }

        // id ile asi takvimi. hayvan yoksa veya kullanici goremiyorsa null
        public async Task<AsiTakvimiDto?> AsiTakvimiGetir(int hayvanId, string kullaniciId, bool admin, bool veteriner)
        {
            var hayvan = await GorulebilirHayvanlar(kullaniciId, admin, veteriner)
                .Include(e => e.AsiKayitlari)
                .FirstOrDefaultAsync(e => e.Id == hayvanId);

            if (hayvan == null)
            {
                return null;
            }

            return TakvimOlustur(hayvan);
        }

        // isimle arama (MCP'de "Pamuk'un asisi ne zaman" diye soruluyor).
        // ayni isimde birden fazla hayvan cikabilir, hepsini donuyoruz
        public async Task<List<AsiTakvimiDto>> AsiTakvimiGetir(string hayvanAdi, string kullaniciId, bool admin, bool veteriner)
        {
            string aranan = hayvanAdi.Trim();

            // sqlite'in lower() fonksiyonu turkce harfleri (Ç, Ş, İ) kucultemedigi icin
            // karsilastirmayi C# tarafinda yapiyoruz (kullanicinin hayvan sayisi zaten az)
            var hayvanlar = await GorulebilirHayvanlar(kullaniciId, admin, veteriner)
                .Include(e => e.AsiKayitlari)
                .ToListAsync();

            return hayvanlar
                .Where(e => string.Equals(e.Ad.Trim(), aranan, StringComparison.CurrentCultureIgnoreCase))
                .Select(h => TakvimOlustur(h))
                .ToList();
        }

        private AsiTakvimiDto TakvimOlustur(EvcilHayvan hayvan)
        {
            DateTime bugun = DateTime.Today;
            DateTime sinir = bugun.AddDays(YaklasanGunSayisi);

            var takvim = new AsiTakvimiDto
            {
                HayvanId = hayvan.Id,
                HayvanAdi = hayvan.Ad,

                // yapilmis butun asilar, yeniden eskiye
                GecmisAsilar = hayvan.AsiKayitlari
                    .OrderByDescending(a => a.YapildigiTarih)
                    .Select(a => AsiDtoOlustur(a))
                    .ToList(),

                // sonraki dozu bugunden sonra olanlar, en yakini once
                YaklasanAsilar = hayvan.AsiKayitlari
                    .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= bugun)
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .Select(a => AsiDtoOlustur(a))
                    .ToList(),

                // sonraki doz tarihi gecmis olanlar
                GecikenAsilar = hayvan.AsiKayitlari
                    .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi < bugun)
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .Select(a => AsiDtoOlustur(a))
                    .ToList()
            };

            return takvim;
        }

        private static AsiDto AsiDtoOlustur(AsiKaydi a)
        {
            return new AsiDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi
            };
        }
    }
}
