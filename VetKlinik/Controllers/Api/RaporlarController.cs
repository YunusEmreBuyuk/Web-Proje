using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api
{
    [Route("api/raporlar")]
    [ApiController]
    [Authorize(Roles = Roller.Admin)]
    public class RaporlarController : ControllerBase
    {
        private readonly VeritabaniContext _db;

        public RaporlarController(VeritabaniContext db)
        {
            _db = db;
        }

        // GET api/raporlar/hizmet-ciro?baslangic=2026-12-01&bitis=2026-12-31
        // hizmet turune gore randevu sayisi ve ciro (ciro sadece tamamlanan randevulardan)
        [HttpGet("hizmet-ciro")]
        public async Task<ActionResult<List<HizmetCiroDto>>> HizmetCiro(DateTime? baslangic, DateTime? bitis)
        {
            if (baslangic != null && bitis != null && baslangic > bitis)
            {
                return BadRequest(new MesajDto("Başlangıç tarihi bitiş tarihinden sonra olamaz."));
            }

            // tarih filtresini veritabaninda uyguluyoruz
            var sorgu = _db.Randevular.AsQueryable();
            if (baslangic != null)
            {
                sorgu = sorgu.Where(r => r.Tarih >= baslangic.Value.Date);
            }
            if (bitis != null)
            {
                sorgu = sorgu.Where(r => r.Tarih < bitis.Value.Date.AddDays(1));
            }

            // iptal ve reddedilenler rapora girmiyor
            var randevular = await sorgu
                .Where(r => r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();

            // sqlite decimal toplama yapamadigi icin gruplama ve toplamayi bellekte LINQ ile yapiyoruz.
            // hizmetler uzerinden gittigimiz icin hic randevusu olmayan hizmet de 0 ile listede cikiyor
            var rapor = hizmetler
                .Select(h => new HizmetCiroDto
                {
                    HizmetId = h.Id,
                    HizmetAdi = h.Ad,
                    RandevuSayisi = randevular.Count(r => r.HizmetId == h.Id),
                    TamamlananSayisi = randevular.Count(r => r.HizmetId == h.Id && r.Durum == RandevuDurumu.Tamamlandi),
                    BekleyenSayisi = randevular.Count(r => r.HizmetId == h.Id && r.Durum == RandevuDurumu.Bekliyor),
                    Ciro = randevular.Where(r => r.HizmetId == h.Id && r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)
                })
                .OrderByDescending(x => x.Ciro)
                .ThenByDescending(x => x.RandevuSayisi)
                .ToList();

            return Ok(rapor);
        }
    }
}
