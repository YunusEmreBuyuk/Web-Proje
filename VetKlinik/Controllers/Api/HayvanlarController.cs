using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    // giris yapmis kullanici: kendi hayvanlari ve asi takvimi
    [Route("api/hayvanlar")]
    [ApiController]
    [Authorize]
    public class HayvanlarController : ControllerBase
    {
        private readonly AsiServisi _asiServisi;

        public HayvanlarController(AsiServisi asiServisi)
        {
            _asiServisi = asiServisi;
        }

        private string KullaniciId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        }

        // GET api/hayvanlar
        [HttpGet]
        public async Task<ActionResult<List<HayvanDto>>> Listele()
        {
            var hayvanlar = await _asiServisi
                .GorulebilirHayvanlar(KullaniciId(), User.IsInRole(Roller.Admin), User.IsInRole(Roller.Veteriner))
                .OrderBy(e => e.Ad)
                .ToListAsync();

            var sonuc = hayvanlar.Select(e => new HayvanDto
            {
                Id = e.Id,
                Ad = e.Ad,
                Tur = e.Tur,
                Irk = e.Irk,
                DogumTarihi = e.DogumTarihi,
                Yas = e.YasMetni,
                Kilo = e.Kilo
            }).ToList();

            return Ok(sonuc);
        }

        // GET api/hayvanlar/4/asilar
        // bir evcil hayvanin asi gecmisi ve yaklasan asilari
        [HttpGet("{id:int}/asilar")]
        public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
        {
            var takvim = await _asiServisi.AsiTakvimiGetir(id, KullaniciId(),
                User.IsInRole(Roller.Admin), User.IsInRole(Roller.Veteriner));

            // baskasinin hayvaniysa da 404: boyle bir hayvan oldugunu belli etmiyoruz
            if (takvim == null)
            {
                return NotFound(new MesajDto("Evcil hayvan bulunamadı."));
            }

            return Ok(takvim);
        }
    }
}
