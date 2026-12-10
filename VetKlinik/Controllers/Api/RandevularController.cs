using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    // uyenin kendi randevulari. randevu olusturma MVC sayfasiyla ayni servisi kullaniyor
    [Route("api/randevular")]
    [ApiController]
    [Authorize(Roles = Roller.Uye)]
    public class RandevularController : ControllerBase
    {
        private readonly VeritabaniContext _db;
        private readonly RandevuServisi _randevuServisi;

        public RandevularController(VeritabaniContext db, RandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        private string KullaniciId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        }

        // GET api/randevular?durum=Bekliyor
        [HttpGet]
        public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum)
        {
            string id = KullaniciId();

            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.EvcilHayvan!.SahipId == id);

            if (durum != null)
            {
                sorgu = sorgu.Where(r => r.Durum == durum);
            }

            var randevular = await sorgu.OrderByDescending(r => r.Tarih).ToListAsync();
            return Ok(randevular.Select(r => RandevuDto.Olustur(r)).ToList());
        }

        // GET api/randevular/7
        [HttpGet("{id:int}")]
        public async Task<ActionResult<RandevuDto>> Getir(int id)
        {
            string kullaniciId = KullaniciId();

            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan!.SahipId == kullaniciId);

            if (randevu == null)
            {
                return NotFound(new MesajDto("Randevu bulunamadı."));
            }

            return Ok(RandevuDto.Olustur(randevu));
        }

        // POST api/randevular  -> 201 ya da 400 (nedeni ile birlikte)
        [HttpPost]
        public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto dto)
        {
            var sonuc = await _randevuServisi.RandevuOlustur(KullaniciId(), dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.Tarih!.Value);

            if (!sonuc.Basarili)
            {
                // cakisma, calisma saati disi vb. -> nedenini acikliyoruz
                return BadRequest(new MesajDto(sonuc.Mesaj));
            }

            // detaylarla birlikte tekrar cekip dto'ya ceviriyoruz
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .FirstAsync(r => r.Id == sonuc.Randevu!.Id);

            return CreatedAtAction(nameof(Getir), new { id = randevu.Id }, RandevuDto.Olustur(randevu));
        }
    }
}
