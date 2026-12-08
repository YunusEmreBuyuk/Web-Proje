using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    // uyeler kendi hayvanlarini, admin herkesin hayvanlarini yonetebilir
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public class EvcilHayvanController : Controller
    {
        private readonly VeritabaniContext _db;
        private readonly UserManager<Kullanici> _kullaniciYonetici;
        private readonly IWebHostEnvironment _ortam;

        private static readonly string[] Turler = { "Kedi", "Köpek", "Kuş", "Tavşan", "Hamster", "Balık", "Sürüngen", "Diğer" };
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaksimumFotoBoyutu = 2 * 1024 * 1024; // 2 MB

        public EvcilHayvanController(VeritabaniContext db, UserManager<Kullanici> kullaniciYonetici, IWebHostEnvironment ortam)
        {
            _db = db;
            _kullaniciYonetici = kullaniciYonetici;
            _ortam = ortam;
        }

        // giris yapan kullanicinin id'si
        private string KullaniciId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        }

        private bool AdminMi()
        {
            return User.IsInRole(Roller.Admin);
        }

        // ONEMLI: hayvanlari hep bu sorgu uzerinden cekiyoruz.
        // uye ise sadece kendi hayvanlari geliyor, boylece adres cubugunda id degistirse bile
        // baskasinin hayvanina ulasamiyor
        private IQueryable<EvcilHayvan> ErisilebilirHayvanlar()
        {
            var sorgu = _db.EvcilHayvanlar.AsQueryable();

            if (!AdminMi())
            {
                string id = KullaniciId();
                sorgu = sorgu.Where(e => e.SahipId == id);
            }

            return sorgu;
        }

        // GET: /EvcilHayvan
        public async Task<IActionResult> Index()
        {
            var hayvanlar = await ErisilebilirHayvanlar()
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari)
                .OrderBy(e => e.Ad)
                .ToListAsync();

            return View(hayvanlar);
        }

        // GET: /EvcilHayvan/Detay/5
        public async Task<IActionResult> Detay(int id)
        {
            var hayvan = await ErisilebilirHayvanlar()
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari)
                .FirstOrDefaultAsync(e => e.Id == id);

            // baskasinin hayvaniysa da "bulunamadi" diyoruz, boyle bir hayvan oldugunu bile belli etmiyoruz
            if (hayvan == null)
            {
                return NotFound();
            }

            ViewBag.YeniAsi = new AsiKaydi { EvcilHayvanId = hayvan.Id, YapildigiTarih = DateTime.Today };
            return View(hayvan);
        }

        // GET: /EvcilHayvan/Ekle
        public async Task<IActionResult> Ekle()
        {
            await FormListeleriniHazirla(null);
            return View(new EvcilHayvan { DogumTarihi = DateTime.Today.AddYears(-1), Kilo = 1 });
        }

        // POST: /EvcilHayvan/Ekle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvan hayvan, IFormFile? fotograf)
        {
            // sahibi formdan gelmiyor (admin haric), kendimiz atiyoruz
            ModelState.Remove("SahipId");

            if (!AdminMi())
            {
                hayvan.SahipId = KullaniciId();
            }
            else if (string.IsNullOrEmpty(hayvan.SahipId) || await _kullaniciYonetici.FindByIdAsync(hayvan.SahipId) == null)
            {
                ModelState.AddModelError("SahipId", "Lütfen hayvan sahibini seçin");
            }

            TarihKontrolu(hayvan);
            FotografKontrolu(fotograf);

            if (!ModelState.IsValid)
            {
                await FormListeleriniHazirla(hayvan.SahipId);
                return View(hayvan);
            }

            if (fotograf != null)
            {
                hayvan.FotografYolu = await FotografKaydet(fotograf);
            }

            _db.EvcilHayvanlar.Add(hayvan);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = hayvan.Ad + " eklendi.";
            return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
        }

        // GET: /EvcilHayvan/Duzenle/5
        public async Task<IActionResult> Duzenle(int id)
        {
            var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
            {
                return NotFound();
            }

            await FormListeleriniHazirla(hayvan.SahipId);
            return View(hayvan);
        }

        // POST: /EvcilHayvan/Duzenle/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, EvcilHayvan hayvan, IFormFile? fotograf)
        {
            if (id != hayvan.Id)
            {
                return BadRequest();
            }

            // once gercekten bu kullanicinin hayvani mi diye bakiyoruz
            var mevcut = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
            if (mevcut == null)
            {
                return NotFound();
            }

            ModelState.Remove("SahipId");
            TarihKontrolu(hayvan);
            FotografKontrolu(fotograf);

            if (AdminMi() && !string.IsNullOrEmpty(hayvan.SahipId) && await _kullaniciYonetici.FindByIdAsync(hayvan.SahipId) == null)
            {
                ModelState.AddModelError("SahipId", "Geçersiz hayvan sahibi");
            }

            if (!ModelState.IsValid)
            {
                hayvan.FotografYolu = mevcut.FotografYolu;
                await FormListeleriniHazirla(mevcut.SahipId);
                return View(hayvan);
            }

            mevcut.Ad = hayvan.Ad;
            mevcut.Tur = hayvan.Tur;
            mevcut.Irk = hayvan.Irk;
            mevcut.DogumTarihi = hayvan.DogumTarihi;
            mevcut.Kilo = hayvan.Kilo;

            // sahibini sadece admin degistirebilir
            if (AdminMi() && !string.IsNullOrEmpty(hayvan.SahipId))
            {
                mevcut.SahipId = hayvan.SahipId;
            }

            if (fotograf != null)
            {
                FotografSil(mevcut.FotografYolu);
                mevcut.FotografYolu = await FotografKaydet(fotograf);
            }

            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Bilgiler güncellendi.";
            return RedirectToAction(nameof(Detay), new { id = mevcut.Id });
        }

        // GET: /EvcilHayvan/Sil/5
        public async Task<IActionResult> Sil(int id)
        {
            var hayvan = await ErisilebilirHayvanlar()
                .Include(e => e.AsiKayitlari)
                .Include(e => e.Randevular)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            return View(hayvan);
        }

        // POST: /EvcilHayvan/Sil/5
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
            {
                return NotFound();
            }

            // asi kayitlari ve randevulari cascade ile siliniyor
            FotografSil(hayvan.FotografYolu);
            _db.EvcilHayvanlar.Remove(hayvan);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = hayvan.Ad + " silindi.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- ASI KAYITLARI ----------------

        // POST: /EvcilHayvan/AsiEkle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiEkle(AsiKaydi asi)
        {
            // asi eklenecek hayvan bu kullanicinin mi
            var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(e => e.Id == asi.EvcilHayvanId);
            if (hayvan == null)
            {
                return NotFound();
            }

            string? hata = AsiKontrolu(asi, hayvan);
            if (hata != null)
            {
                TempData["Hata"] = hata;
            }
            else
            {
                _db.AsiKayitlari.Add(asi);
                await _db.SaveChangesAsync();
                TempData["Mesaj"] = "Aşı kaydı eklendi.";
            }

            return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
        }

        // GET: /EvcilHayvan/AsiDuzenle/3
        public async Task<IActionResult> AsiDuzenle(int id)
        {
            var asi = await AsiGetir(id);
            if (asi == null)
            {
                return NotFound();
            }

            return View(asi);
        }

        // POST: /EvcilHayvan/AsiDuzenle/3
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiDuzenle(int id, AsiKaydi asi)
        {
            var mevcut = await AsiGetir(id);
            if (mevcut == null)
            {
                return NotFound();
            }

            string? hata = AsiKontrolu(asi, mevcut.EvcilHayvan!);
            if (hata != null)
            {
                ModelState.AddModelError("", hata);
            }

            if (!ModelState.IsValid)
            {
                asi.Id = mevcut.Id;
                asi.EvcilHayvanId = mevcut.EvcilHayvanId;
                asi.EvcilHayvan = mevcut.EvcilHayvan;
                return View(asi);
            }

            mevcut.AsiAdi = asi.AsiAdi;
            mevcut.YapildigiTarih = asi.YapildigiTarih;
            mevcut.SonrakiDozTarihi = asi.SonrakiDozTarihi;
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Detay), new { id = mevcut.EvcilHayvanId });
        }

        // POST: /EvcilHayvan/AsiSil/3
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiSil(int id)
        {
            var asi = await AsiGetir(id);
            if (asi == null)
            {
                return NotFound();
            }

            int hayvanId = asi.EvcilHayvanId;
            _db.AsiKayitlari.Remove(asi);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Detay), new { id = hayvanId });
        }

        // ---------------- YARDIMCI METOTLAR ----------------

        // asi kaydini, sadece kullanicinin erisebildigi bir hayvana aitse getiriyor
        private async Task<AsiKaydi?> AsiGetir(int asiId)
        {
            var hayvanIdleri = ErisilebilirHayvanlar().Select(e => e.Id);

            return await _db.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == asiId && hayvanIdleri.Contains(a.EvcilHayvanId));
        }

        private string? AsiKontrolu(AsiKaydi asi, EvcilHayvan hayvan)
        {
            if (string.IsNullOrWhiteSpace(asi.AsiAdi))
            {
                return "Aşı adı boş bırakılamaz.";
            }
            if (asi.YapildigiTarih > DateTime.Today)
            {
                return "Yapıldığı tarih ileri bir tarih olamaz.";
            }
            if (asi.YapildigiTarih < hayvan.DogumTarihi)
            {
                return "Aşı tarihi hayvanın doğum tarihinden önce olamaz.";
            }
            if (asi.SonrakiDozTarihi != null && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
            {
                return "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.";
            }
            return null;
        }

        private void TarihKontrolu(EvcilHayvan hayvan)
        {
            if (hayvan.DogumTarihi > DateTime.Today)
            {
                ModelState.AddModelError("DogumTarihi", "Doğum tarihi ileri bir tarih olamaz");
            }
            else if (hayvan.DogumTarihi < DateTime.Today.AddYears(-50))
            {
                ModelState.AddModelError("DogumTarihi", "Geçerli bir doğum tarihi giriniz");
            }
        }

        private void FotografKontrolu(IFormFile? fotograf)
        {
            if (fotograf == null)
            {
                return;
            }

            string uzanti = Path.GetExtension(fotograf.FileName).ToLower();
            if (!IzinliUzantilar.Contains(uzanti))
            {
                ModelState.AddModelError("FotografYolu", "Sadece jpg, png veya webp yüklenebilir");
            }
            if (fotograf.Length > MaksimumFotoBoyutu)
            {
                ModelState.AddModelError("FotografYolu", "Fotoğraf en fazla 2 MB olabilir");
            }
        }

        // fotografi wwwroot/uploads/hayvanlar klasorune rastgele bir isimle kaydediyoruz
        private async Task<string> FotografKaydet(IFormFile fotograf)
        {
            string klasor = Path.Combine(_ortam.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);

            string dosyaAdi = Guid.NewGuid().ToString() + Path.GetExtension(fotograf.FileName).ToLower();
            string tamYol = Path.Combine(klasor, dosyaAdi);

            using (var akis = new FileStream(tamYol, FileMode.Create))
            {
                await fotograf.CopyToAsync(akis);
            }

            return "/uploads/hayvanlar/" + dosyaAdi;
        }

        private void FotografSil(string? yol)
        {
            if (string.IsNullOrEmpty(yol))
            {
                return;
            }

            string tamYol = Path.Combine(_ortam.WebRootPath, yol.TrimStart('/'));
            if (System.IO.File.Exists(tamYol))
            {
                System.IO.File.Delete(tamYol);
            }
        }

        private async Task FormListeleriniHazirla(string? seciliSahipId)
        {
            ViewBag.Turler = new SelectList(Turler);

            // admin hayvan eklerken sahibini secebilsin
            if (AdminMi())
            {
                var uyeler = await _kullaniciYonetici.GetUsersInRoleAsync(Roller.Uye);
                ViewBag.Sahipler = new SelectList(uyeler.OrderBy(u => u.AdSoyad)
                    .Select(u => new { u.Id, Ad = u.AdSoyad + " (" + u.Email + ")" }), "Id", "Ad", seciliSahipId);
            }
        }
    }
}
