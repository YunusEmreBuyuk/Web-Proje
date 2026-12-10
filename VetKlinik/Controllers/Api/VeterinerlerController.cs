using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    // herkese acik: veteriner listesi ve uygun hekimler
    [Route("api/veterinerler")]
    [ApiController]
    public class VeterinerlerController : ControllerBase
    {
        private readonly VeritabaniContext _db;
        private readonly RandevuServisi _randevuServisi;

        public VeterinerlerController(VeritabaniContext db, RandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        // GET api/veterinerler
        // GET api/veterinerler?uzmanlik=cerrahi&hizmetId=2&klinikId=1
        [HttpGet]
        public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik, int? hizmetId, int? klinikId)
        {
            var sorgu = _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .AsQueryable();

            // LINQ ile filtreleme
            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                sorgu = sorgu.Where(v => v.UzmanlikAlani.Contains(uzmanlik));
            }
            if (hizmetId != null)
            {
                sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
            }
            if (klinikId != null)
            {
                sorgu = sorgu.Where(v => v.KlinikId == klinikId);
            }

            var veterinerler = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();

            // entity yerine dto donuyoruz
            var sonuc = veterinerler.Select(v => DtoyaCevir(v)).ToList();
            return Ok(sonuc);
        }

        // GET api/veterinerler/3
        [HttpGet("{id:int}")]
        public async Task<ActionResult<VeterinerDto>> Getir(int id)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null)
            {
                return NotFound(new MesajDto("Veteriner bulunamadı."));
            }

            return Ok(DtoyaCevir(vet));
        }

        // GET api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15
        // belirli bir tarihte, secilen hizmet icin bos saati olan hekimler
        [HttpGet("uygun")]
        public async Task<ActionResult<List<UygunHekimDto>>> UygunHekimler(int? hizmetId, DateTime? tarih)
        {
            if (hizmetId == null || tarih == null)
            {
                return BadRequest(new MesajDto("hizmetId ve tarih parametreleri zorunludur. Örnek: ?hizmetId=1&tarih=2026-12-15"));
            }
            if (tarih.Value.Date < DateTime.Today)
            {
                return BadRequest(new MesajDto("Geçmiş bir tarih için uygun hekim aranamaz."));
            }
            if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            {
                return NotFound(new MesajDto("Hizmet bulunamadı."));
            }

            // bos saat hesabi serviste (MVC sayfasi ve MCP de ayni metodu kullaniyor)
            var saatler = await _randevuServisi.UygunSaatleriGetir(hizmetId.Value, tarih.Value);

            var vetIdleri = saatler.Select(s => s.VeterinerId).Distinct().ToList();
            var uzmanliklar = await _db.Veterinerler
                .Where(v => vetIdleri.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, v => v.UzmanlikAlani);

            // saatleri veterinere gore grupla
            var sonuc = saatler
                .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
                .Select(g => new UygunHekimDto
                {
                    VeterinerId = g.Key.VeterinerId,
                    AdSoyad = g.Key.VeterinerAdi,
                    UzmanlikAlani = uzmanliklar[g.Key.VeterinerId],
                    BosSaatler = g.Select(s => s.Saat).ToList()
                })
                .ToList();

            return Ok(sonuc);
        }

        private static VeterinerDto DtoyaCevir(Models.Veteriner v)
        {
            return new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                UzmanlikAlanlari = v.UzmanlikAlani
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList(),
                KlinikAdi = v.Klinik?.Ad,
                Hizmetler = v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList()
            };
        }
    }
}
