using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = Roller.Admin)]
    public class KlinikController : Controller
    {
        private readonly VeritabaniContext _db;

        public KlinikController(VeritabaniContext db)
        {
            _db = db;
        }

        // GET: /Klinik
        public async Task<IActionResult> Index()
        {
            var klinikler = await _db.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .OrderBy(k => k.Ad)
                .ToListAsync();

            return View(klinikler);
        }

        // GET: /Klinik/Detay/5
        public async Task<IActionResult> Detay(int id)
        {
            var klinik = await _db.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (klinik == null)
            {
                return NotFound();
            }

            return View(klinik);
        }

        // GET: /Klinik/Ekle
        public IActionResult Ekle()
        {
            var klinik = new Klinik
            {
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(18, 0, 0)
            };
            return View(klinik);
        }

        // POST: /Klinik/Ekle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(Klinik klinik)
        {
            SaatKontrolu(klinik);

            if (!ModelState.IsValid)
            {
                return View(klinik);
            }

            _db.Klinikler.Add(klinik);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Klinik eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Klinik/Duzenle/5
        public async Task<IActionResult> Duzenle(int id)
        {
            var klinik = await _db.Klinikler.FindAsync(id);
            if (klinik == null)
            {
                return NotFound();
            }

            return View(klinik);
        }

        // POST: /Klinik/Duzenle/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, Klinik klinik)
        {
            if (id != klinik.Id)
            {
                return BadRequest();
            }

            SaatKontrolu(klinik);

            if (!ModelState.IsValid)
            {
                return View(klinik);
            }

            var mevcut = await _db.Klinikler.FindAsync(id);
            if (mevcut == null)
            {
                return NotFound();
            }

            mevcut.Ad = klinik.Ad;
            mevcut.Adres = klinik.Adres;
            mevcut.Telefon = klinik.Telefon;
            mevcut.AcilisSaati = klinik.AcilisSaati;
            mevcut.KapanisSaati = klinik.KapanisSaati;

            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Klinik güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Klinik/Sil/5
        public async Task<IActionResult> Sil(int id)
        {
            var klinik = await _db.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (klinik == null)
            {
                return NotFound();
            }

            return View(klinik);
        }

        // POST: /Klinik/Sil/5
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var klinik = await _db.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (klinik == null)
            {
                return NotFound();
            }

            // hizmeti veya veterineri olan klinik silinirse onlar da gider, buna izin vermiyoruz
            if (klinik.Hizmetler.Count > 0 || klinik.Veterinerler.Count > 0)
            {
                TempData["Hata"] = "Bu kliniğe bağlı hizmet veya veteriner olduğu için silinemez. Önce onları silin.";
                return RedirectToAction(nameof(Index));
            }

            _db.Klinikler.Remove(klinik);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Klinik silindi.";
            return RedirectToAction(nameof(Index));
        }

        // kapanis saati acilistan sonra olmali
        private void SaatKontrolu(Klinik klinik)
        {
            if (klinik.KapanisSaati <= klinik.AcilisSaati)
            {
                ModelState.AddModelError("KapanisSaati", "Kapanış saati açılış saatinden sonra olmalıdır");
            }
        }
    }
}
