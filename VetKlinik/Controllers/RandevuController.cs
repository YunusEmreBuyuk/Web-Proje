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
    // uyenin randevu alma ve kendi randevularini gorme sayfalari
    [Authorize(Roles = Roller.Uye)]
    public class RandevuController : Controller
    {
        private readonly VeritabaniContext _db;
        private readonly RandevuServisi _randevuServisi;

        public RandevuController(VeritabaniContext db, RandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        private string KullaniciId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        }

        // GET: /Randevu  (Randevularim)
        public async Task<IActionResult> Index()
        {
            string id = KullaniciId();

            // sadece kendi hayvanlarinin randevulari
            var randevular = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.EvcilHayvan!.SahipId == id)
                .ToListAsync();

            // once yaklasan randevular (en yakini en ustte), sonra gecmis randevular (en yenisi ustte)
            DateTime simdi = DateTime.Now;
            var gelecek = randevular.Where(r => r.Tarih >= simdi).OrderBy(r => r.Tarih);
            var gecmis = randevular.Where(r => r.Tarih < simdi).OrderByDescending(r => r.Tarih);

            return View(gelecek.Concat(gecmis).ToList());
        }

        // GET: /Randevu/Al
        public async Task<IActionResult> Al(int? hayvanId)
        {
            string id = KullaniciId();

            if (!await _db.EvcilHayvanlar.AnyAsync(e => e.SahipId == id))
            {
                TempData["Hata"] = "Randevu alabilmek için önce evcil hayvanınızı eklemelisiniz.";
                return RedirectToAction("Ekle", "EvcilHayvan");
            }

            var model = new RandevuAlViewModel();
            if (hayvanId != null)
            {
                model.EvcilHayvanId = hayvanId.Value;
            }

            await FormListeleriniHazirla(model);
            return View(model);
        }

        // POST: /Randevu/Al
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Al(RandevuAlViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await FormListeleriniHazirla(model);
                return View(model);
            }

            DateTime tarih = model.Tarih.Date + model.Saat;

            // butun kontroller serviste yapiliyor
            var sonuc = await _randevuServisi.RandevuOlustur(KullaniciId(), model.EvcilHayvanId, model.HizmetId, model.VeterinerId, tarih);

            if (!sonuc.Basarili)
            {
                // kullaniciyi neden olmadigi konusunda uyar
                ModelState.AddModelError("", sonuc.Mesaj);
                await FormListeleriniHazirla(model);
                return View(model);
            }

            TempData["Mesaj"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // GET: /Randevu/UygunSaatler?hizmetId=1&tarih=2026-12-10
        // randevu formundaki "bos saatler" listesi jquery ile buradan doluyor
        [HttpGet]
        public async Task<IActionResult> UygunSaatler(int hizmetId, DateTime tarih)
        {
            var saatler = await _randevuServisi.UygunSaatleriGetir(hizmetId, tarih);
            return Json(saatler);
        }

        // POST: /Randevu/Iptal/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Iptal(int id)
        {
            var sonuc = await _randevuServisi.UyeIptalEt(KullaniciId(), id);

            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = sonuc.Mesaj;
            }
            else
            {
                TempData["Hata"] = sonuc.Mesaj;
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task FormListeleriniHazirla(RandevuAlViewModel model)
        {
            string id = KullaniciId();

            var hayvanlar = await _db.EvcilHayvanlar
                .Where(e => e.SahipId == id)
                .OrderBy(e => e.Ad)
                .ToListAsync();

            var hizmetler = await _db.Hizmetler
                .Include(h => h.Klinik)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", model.EvcilHayvanId);
            ViewBag.Hizmetler = hizmetler;

            // veteriner listesini hizmete gore javascript ile filtreleyecegiz
            ViewBag.Veterinerler = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .OrderBy(v => v.AdSoyad)
                .Select(v => new
                {
                    id = v.Id,
                    ad = v.AdSoyad,
                    uzmanlik = v.UzmanlikAlani,
                    hizmetler = v.Hizmetler.Select(h => h.Id).ToList()
                })
                .ToListAsync();
        }
    }
}
