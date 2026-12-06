using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = Roller.Admin)]
    public class HizmetController : Controller
    {
        private readonly VeritabaniContext _db;

        public HizmetController(VeritabaniContext db)
        {
            _db = db;
        }

        // GET: /Hizmet
        public async Task<IActionResult> Index(int? klinikId)
        {
            var sorgu = _db.Hizmetler
                .Include(h => h.Klinik)
                .Include(h => h.Veterinerler)
                .AsQueryable();

            // listeyi klinige gore filtreleme
            if (klinikId != null)
            {
                sorgu = sorgu.Where(h => h.KlinikId == klinikId);
            }

            var hizmetler = await sorgu.OrderBy(h => h.Ad).ToListAsync();

            ViewBag.Klinikler = new SelectList(_db.Klinikler.OrderBy(k => k.Ad), "Id", "Ad", klinikId);
            return View(hizmetler);
        }

        // GET: /Hizmet/Detay/5
        public async Task<IActionResult> Detay(int id)
        {
            var hizmet = await _db.Hizmetler
                .Include(h => h.Klinik)
                .Include(h => h.Veterinerler)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet == null)
            {
                return NotFound();
            }

            return View(hizmet);
        }

        // GET: /Hizmet/Ekle
        public IActionResult Ekle()
        {
            KlinikListesiHazirla(null);
            return View(new Hizmet { SureDakika = 30 });
        }

        // POST: /Hizmet/Ekle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(Hizmet hizmet)
        {
            KlinikKontrolu(hizmet);

            if (!ModelState.IsValid)
            {
                KlinikListesiHazirla(hizmet.KlinikId);
                return View(hizmet);
            }

            _db.Hizmetler.Add(hizmet);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Hizmet eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Hizmet/Duzenle/5
        public async Task<IActionResult> Duzenle(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            KlinikListesiHazirla(hizmet.KlinikId);
            return View(hizmet);
        }

        // POST: /Hizmet/Duzenle/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, Hizmet hizmet)
        {
            if (id != hizmet.Id)
            {
                return BadRequest();
            }

            KlinikKontrolu(hizmet);

            if (!ModelState.IsValid)
            {
                KlinikListesiHazirla(hizmet.KlinikId);
                return View(hizmet);
            }

            var mevcut = await _db.Hizmetler.FindAsync(id);
            if (mevcut == null)
            {
                return NotFound();
            }

            mevcut.Ad = hizmet.Ad;
            mevcut.Aciklama = hizmet.Aciklama;
            mevcut.SureDakika = hizmet.SureDakika;
            mevcut.Ucret = hizmet.Ucret;
            mevcut.KlinikId = hizmet.KlinikId;

            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Hizmet güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Hizmet/Sil/5
        public async Task<IActionResult> Sil(int id)
        {
            var hizmet = await _db.Hizmetler
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet == null)
            {
                return NotFound();
            }

            ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
            return View(hizmet);
        }

        // POST: /Hizmet/Sil/5
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var hizmet = await _db.Hizmetler
                .Include(h => h.Veterinerler)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet == null)
            {
                return NotFound();
            }

            // randevusu olan hizmet silinemez (veritabaninda da Restrict yaptik)
            bool randevusuVar = await _db.Randevular.AnyAsync(r => r.HizmetId == id);
            if (randevusuVar)
            {
                TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            // veterinerlerle olan baglantisi (ara tablo) otomatik silinir
            _db.Hizmetler.Remove(hizmet);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Hizmet silindi.";
            return RedirectToAction(nameof(Index));
        }

        private void KlinikListesiHazirla(int? seciliKlinikId)
        {
            ViewBag.Klinikler = new SelectList(_db.Klinikler.OrderBy(k => k.Ad), "Id", "Ad", seciliKlinikId);
        }

        // formdan gelen klinik id gercekten var mi
        private void KlinikKontrolu(Hizmet hizmet)
        {
            if (!_db.Klinikler.Any(k => k.Id == hizmet.KlinikId))
            {
                ModelState.AddModelError("KlinikId", "Lütfen bir klinik seçin");
            }
        }
    }
}
