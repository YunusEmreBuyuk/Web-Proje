using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    // veteriner kendi randevularini, admin butun randevulari buradan yonetiyor
    [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
    public class RandevuYonetimiController : Controller
    {
        private readonly VeritabaniContext _db;
        private readonly RandevuServisi _randevuServisi;

        public RandevuYonetimiController(VeritabaniContext db, RandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        private string KullaniciId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        }

        private bool AdminMi()
        {
            return User.IsInRole(Roller.Admin);
        }

        // GET: /RandevuYonetimi?durum=Bekliyor&tarih=2026-12-10&veterinerId=2
        public async Task<IActionResult> Index(RandevuDurumu? durum, DateTime? tarih, int? veterinerId)
        {
            // yetki filtresi serviste: veteriner baskasinin randevusunu hic goremiyor
            var sorgu = _randevuServisi.YonetilebilirRandevular(KullaniciId(), AdminMi())
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .AsQueryable();

            // ozet kutulari icin filtre uygulanmadan once sayiyoruz
            DateTime bugun = DateTime.Today;
            ViewBag.BekleyenSayisi = await sorgu.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
            ViewBag.BugunkuSayisi = await sorgu.CountAsync(r => r.Tarih >= bugun && r.Tarih < bugun.AddDays(1)
                                                               && r.Durum == RandevuDurumu.Onaylandi);
            ViewBag.TamamlananSayisi = await sorgu.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi);

            if (durum != null)
            {
                sorgu = sorgu.Where(r => r.Durum == durum);
            }
            if (tarih != null)
            {
                DateTime gun = tarih.Value.Date;
                sorgu = sorgu.Where(r => r.Tarih >= gun && r.Tarih < gun.AddDays(1));
            }
            if (veterinerId != null && AdminMi())
            {
                sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);
            }

            // once bekleyenler, sonra tarihe gore
            var randevular = await sorgu
                .OrderBy(r => r.Durum == RandevuDurumu.Bekliyor ? 0 : 1)
                .ThenBy(r => r.Tarih)
                .ToListAsync();

            ViewBag.SeciliDurum = durum;
            ViewBag.SeciliTarih = tarih?.ToString("yyyy-MM-dd");

            if (AdminMi())
            {
                ViewBag.Veterinerler = new SelectList(_db.Veterinerler.OrderBy(v => v.AdSoyad), "Id", "AdSoyad", veterinerId);
            }

            return View(randevular);
        }

        // GET: /RandevuYonetimi/Detay/5
        // veteriner muayeneden once hayvanin bilgilerini, asilarini ve gecmis muayenelerini gorsun
        public async Task<IActionResult> Detay(int id)
        {
            var randevu = await _randevuServisi.YonetilebilirRandevular(KullaniciId(), AdminMi())
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.AsiKayitlari)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
            {
                return NotFound();
            }

            // ayni hayvanin daha once tamamlanmis muayeneleri
            ViewBag.GecmisMuayeneler = await _db.Randevular
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.EvcilHayvanId == randevu.EvcilHayvanId
                         && r.Id != randevu.Id
                         && r.Durum == RandevuDurumu.Tamamlandi)
                .OrderByDescending(r => r.Tarih)
                .ToListAsync();

            return View(randevu);
        }

        // POST: /RandevuYonetimi/Onayla/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id, string? donus)
        {
            var sonuc = await _randevuServisi.Onayla(id, KullaniciId(), AdminMi());
            SonucuGoster(sonuc);
            return Geri(donus, id);
        }

        // POST: /RandevuYonetimi/Reddet/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id, string? donus)
        {
            var sonuc = await _randevuServisi.Reddet(id, KullaniciId(), AdminMi());
            SonucuGoster(sonuc);
            return Geri(donus, id);
        }

        // GET: /RandevuYonetimi/Tamamla/5
        public async Task<IActionResult> Tamamla(int id)
        {
            var randevu = await _randevuServisi.YonetilebilirRandevular(KullaniciId(), AdminMi())
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
            {
                return NotFound();
            }

            ViewBag.Randevu = randevu;
            return View(new MuayeneNotuViewModel { RandevuId = randevu.Id, MuayeneNotu = randevu.MuayeneNotu ?? "" });
        }

        // POST: /RandevuYonetimi/Tamamla/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Tamamla(int id, MuayeneNotuViewModel model)
        {
            if (id != model.RandevuId)
            {
                return BadRequest();
            }

            if (ModelState.IsValid)
            {
                var sonuc = await _randevuServisi.Tamamla(id, KullaniciId(), AdminMi(), model.MuayeneNotu);
                if (sonuc.Basarili)
                {
                    TempData["Mesaj"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Detay), new { id });
                }

                ModelState.AddModelError("", sonuc.Mesaj);
            }

            var randevu = await _randevuServisi.YonetilebilirRandevular(KullaniciId(), AdminMi())
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
            {
                return NotFound();
            }

            ViewBag.Randevu = randevu;
            return View(model);
        }

        // ---------------- ADMIN: DUZENLE / SIL ----------------

        // GET: /RandevuYonetimi/Duzenle/5
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Duzenle(int id)
        {
            var randevu = await RandevuDetayliGetir(id);
            if (randevu == null)
            {
                return NotFound();
            }

            var model = new RandevuDuzenleViewModel
            {
                RandevuId = randevu.Id,
                VeterinerId = randevu.VeterinerId,
                Tarih = randevu.Tarih.Date,
                Saat = randevu.Tarih.TimeOfDay
            };

            DuzenleFormuHazirla(randevu);
            return View(model);
        }

        // POST: /RandevuYonetimi/Duzenle/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Duzenle(int id, RandevuDuzenleViewModel model)
        {
            if (id != model.RandevuId)
            {
                return BadRequest();
            }

            if (ModelState.IsValid)
            {
                // kontroller serviste: randevu alirken kullanilan kurallarin aynisi
                var sonuc = await _randevuServisi.RandevuGuncelle(id, model.VeterinerId, model.Tarih.Date + model.Saat);
                if (sonuc.Basarili)
                {
                    TempData["Mesaj"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Detay), new { id });
                }

                ModelState.AddModelError("", sonuc.Mesaj);
            }

            var randevu = await RandevuDetayliGetir(id);
            if (randevu == null)
            {
                return NotFound();
            }

            DuzenleFormuHazirla(randevu);
            return View(model);
        }

        // GET: /RandevuYonetimi/Sil/5
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> Sil(int id)
        {
            var randevu = await RandevuDetayliGetir(id);
            if (randevu == null)
            {
                return NotFound();
            }

            return View(randevu);
        }

        // POST: /RandevuYonetimi/Sil/5
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roller.Admin)]
        public async Task<IActionResult> SilOnay(int id)
        {
            var sonuc = await _randevuServisi.RandevuSil(id);
            SonucuGoster(sonuc);
            return RedirectToAction(nameof(Index));
        }

        private async Task<Randevu?> RandevuDetayliGetir(int id)
        {
            return await _db.Randevular
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        // sadece randevudaki hizmeti verebilen veterinerler listelenir
        private void DuzenleFormuHazirla(Randevu randevu)
        {
            var veterinerler = _db.Veterinerler
                .Where(v => v.Hizmetler.Any(h => h.Id == randevu.HizmetId))
                .OrderBy(v => v.AdSoyad)
                .ToList();

            ViewBag.Veterinerler = new SelectList(veterinerler, "Id", "AdSoyad");
            ViewBag.Randevu = randevu;
        }

        private void SonucuGoster(RandevuSonucu sonuc)
        {
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = sonuc.Mesaj;
            }
            else
            {
                TempData["Hata"] = sonuc.Mesaj;
            }
        }

        // islemden sonra listeye mi detaya mi donulecek
        private IActionResult Geri(string? donus, int id)
        {
            if (donus == "detay")
            {
                return RedirectToAction(nameof(Detay), new { id });
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
