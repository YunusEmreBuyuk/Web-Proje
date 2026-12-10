using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api
{
    // listeleme herkese acik, ekleme/guncelleme/silme sadece admin
    [Route("api/hizmetler")]
    [ApiController]
    public class HizmetlerController : ControllerBase
    {
        private readonly VeritabaniContext _db;

        public HizmetlerController(VeritabaniContext db)
        {
            _db = db;
        }

        // GET api/hizmetler?klinikId=1&enFazlaSure=60
        [HttpGet]
        public async Task<ActionResult<List<HizmetDto>>> Listele(int? klinikId, int? enFazlaSure)
        {
            var sorgu = _db.Hizmetler.AsQueryable();

            if (klinikId != null)
            {
                sorgu = sorgu.Where(h => h.KlinikId == klinikId);
            }
            if (enFazlaSure != null)
            {
                sorgu = sorgu.Where(h => h.SureDakika <= enFazlaSure);
            }

            // Select ile dogrudan dto'ya ceviriyoruz, sadece gereken kolonlar cekiliyor
            var hizmetler = await sorgu
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret,
                    KlinikId = h.KlinikId,
                    KlinikAdi = h.Klinik!.Ad,
                    VeterinerSayisi = h.Veterinerler.Count
                })
                .ToListAsync();

            return Ok(hizmetler);
        }

        // GET api/hizmetler/2
        [HttpGet("{id:int}")]
        public async Task<ActionResult<HizmetDto>> Getir(int id)
        {
            var hizmet = await _db.Hizmetler
                .Where(h => h.Id == id)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret,
                    KlinikId = h.KlinikId,
                    KlinikAdi = h.Klinik!.Ad,
                    VeterinerSayisi = h.Veterinerler.Count
                })
                .FirstOrDefaultAsync();

            if (hizmet == null)
            {
                return NotFound(new MesajDto("Hizmet bulunamadı."));
            }

            return Ok(hizmet);
        }

        // POST api/hizmetler  -> 201 Created
        [HttpPost]
        [Authorize(Roles = Roller.Admin)]
        public async Task<ActionResult<HizmetDto>> Ekle(HizmetKaydetDto dto)
        {
            // dto'daki [Required], [Range] kurallari tutmazsa [ApiController] otomatik 400 donuyor

            var klinik = await _db.Klinikler.FindAsync(dto.KlinikId);
            if (klinik == null)
            {
                return BadRequest(new MesajDto("Klinik bulunamadı."));
            }

            var hizmet = new Hizmet
            {
                Ad = dto.Ad,
                Aciklama = dto.Aciklama,
                SureDakika = dto.SureDakika,
                Ucret = dto.Ucret,
                KlinikId = dto.KlinikId
            };

            _db.Hizmetler.Add(hizmet);
            await _db.SaveChangesAsync();

            var sonuc = new HizmetDto
            {
                Id = hizmet.Id,
                Ad = hizmet.Ad,
                Aciklama = hizmet.Aciklama,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                KlinikId = hizmet.KlinikId,
                KlinikAdi = klinik.Ad,
                VeterinerSayisi = 0
            };

            // 201 + Location basligi: /api/hizmetler/{yeniId}
            return CreatedAtAction(nameof(Getir), new { id = hizmet.Id }, sonuc);
        }

        // PUT api/hizmetler/2  -> 204 No Content
        [HttpPut("{id:int}")]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Guncelle(int id, HizmetKaydetDto dto)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound(new MesajDto("Hizmet bulunamadı."));
            }
            if (!await _db.Klinikler.AnyAsync(k => k.Id == dto.KlinikId))
            {
                return BadRequest(new MesajDto("Klinik bulunamadı."));
            }

            hizmet.Ad = dto.Ad;
            hizmet.Aciklama = dto.Aciklama;
            hizmet.SureDakika = dto.SureDakika;
            hizmet.Ucret = dto.Ucret;
            hizmet.KlinikId = dto.KlinikId;

            await _db.SaveChangesAsync();
            return NoContent();
        }

        // DELETE api/hizmetler/2  -> 204, randevusu varsa 409 Conflict
        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Sil(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound(new MesajDto("Hizmet bulunamadı."));
            }
            if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
            {
                return Conflict(new MesajDto("Bu hizmete ait randevular olduğu için silinemez."));
            }

            _db.Hizmetler.Remove(hizmet);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
