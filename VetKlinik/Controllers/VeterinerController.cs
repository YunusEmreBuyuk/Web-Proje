using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = Roller.Admin)]
    public class VeterinerController : Controller
    {
        private readonly VeritabaniContext _db;
        private readonly UserManager<Kullanici> _kullaniciYonetici;

        public VeterinerController(VeritabaniContext db, UserManager<Kullanici> kullaniciYonetici)
        {
            _db = db;
            _kullaniciYonetici = kullaniciYonetici;
        }

        // GET: /Veteriner?arama=cerrahi&hizmetId=2
        public async Task<IActionResult> Index(string? arama, int? hizmetId)
        {
            var sorgu = _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .AsQueryable();

            // isimde veya uzmanlik alaninda arama
            if (!string.IsNullOrWhiteSpace(arama))
            {
                sorgu = sorgu.Where(v => v.AdSoyad.Contains(arama) || v.UzmanlikAlani.Contains(arama));
            }

            // secilen hizmeti verebilen veterinerler
            if (hizmetId != null)
            {
                sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
            }

            var veterinerler = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();

            ViewBag.Arama = arama;
            ViewBag.Hizmetler = new SelectList(_db.Hizmetler.OrderBy(h => h.Ad), "Id", "Ad", hizmetId);
            return View(veterinerler);
        }

        // GET: /Veteriner/Detay/5
        public async Task<IActionResult> Detay(int id)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .Include(v => v.CalismaSaatleri)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null)
            {
                return NotFound();
            }

            return View(vet);
        }

        // GET: /Veteriner/Ekle
        public IActionResult Ekle()
        {
            FormListeleriniHazirla();
            return View(new VeterinerFormViewModel());
        }

        // POST: /Veteriner/Ekle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(VeterinerFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Sifre))
            {
                ModelState.AddModelError("Sifre", "Yeni veteriner için giriş şifresi girilmelidir");
            }

            if (await _kullaniciYonetici.FindByEmailAsync(model.Email) != null)
            {
                ModelState.AddModelError("Email", "Bu e-posta ile kayıtlı bir hesap zaten var");
            }

            HizmetKontrolu(model);

            if (!ModelState.IsValid)
            {
                FormListeleriniHazirla();
                return View(model);
            }

            // once veterinerin giris hesabini olusturuyoruz
            var hesap = new Kullanici
            {
                UserName = model.Email,
                Email = model.Email,
                AdSoyad = model.AdSoyad,
                PhoneNumber = model.Telefon,
                EmailConfirmed = true
            };

            var sonuc = await _kullaniciYonetici.CreateAsync(hesap, model.Sifre!);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                {
                    ModelState.AddModelError("", hata.Description);
                }
                FormListeleriniHazirla();
                return View(model);
            }

            await _kullaniciYonetici.AddToRoleAsync(hesap, Roller.Veteriner);

            var vet = new Veteriner
            {
                AdSoyad = model.AdSoyad,
                UzmanlikAlani = model.UzmanlikAlani,
                Telefon = model.Telefon,
                Email = model.Email,
                KlinikId = model.KlinikId,
                KullaniciId = hesap.Id
            };

            vet.Hizmetler = await _db.Hizmetler.Where(h => model.SeciliHizmetler.Contains(h.Id)).ToListAsync();

            _db.Veterinerler.Add(vet);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Veteriner eklendi. Şimdi çalışma saatlerini girebilirsiniz.";
            return RedirectToAction(nameof(CalismaSaatleri), new { id = vet.Id });
        }

        // GET: /Veteriner/Duzenle/5
        public async Task<IActionResult> Duzenle(int id)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null)
            {
                return NotFound();
            }

            var model = new VeterinerFormViewModel
            {
                Id = vet.Id,
                AdSoyad = vet.AdSoyad,
                UzmanlikAlani = vet.UzmanlikAlani,
                Telefon = vet.Telefon,
                Email = vet.Email ?? "",
                KlinikId = vet.KlinikId,
                SeciliHizmetler = vet.Hizmetler.Select(h => h.Id).ToList()
            };

            FormListeleriniHazirla();
            return View(model);
        }

        // POST: /Veteriner/Duzenle/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, VeterinerFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var vet = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null)
            {
                return NotFound();
            }

            // e-posta degistiyse baska hesapta kullaniliyor mu
            var ayniEmail = await _kullaniciYonetici.FindByEmailAsync(model.Email);
            if (ayniEmail != null && ayniEmail.Id != vet.KullaniciId)
            {
                ModelState.AddModelError("Email", "Bu e-posta başka bir hesapta kullanılıyor");
            }

            HizmetKontrolu(model);

            if (!ModelState.IsValid)
            {
                FormListeleriniHazirla();
                return View(model);
            }

            vet.AdSoyad = model.AdSoyad;
            vet.UzmanlikAlani = model.UzmanlikAlani;
            vet.Telefon = model.Telefon;
            vet.Email = model.Email;
            vet.KlinikId = model.KlinikId;

            // hizmetleri bastan kuruyoruz, ara tabloyu EF kendisi guncelliyor
            vet.Hizmetler.Clear();
            vet.Hizmetler.AddRange(await _db.Hizmetler.Where(h => model.SeciliHizmetler.Contains(h.Id)).ToListAsync());

            await _db.SaveChangesAsync();

            // giris hesabini da guncelle
            if (vet.KullaniciId != null)
            {
                var hesap = await _kullaniciYonetici.FindByIdAsync(vet.KullaniciId);
                if (hesap != null)
                {
                    hesap.AdSoyad = model.AdSoyad;
                    hesap.Email = model.Email;
                    hesap.UserName = model.Email;
                    hesap.PhoneNumber = model.Telefon;
                    await _kullaniciYonetici.UpdateAsync(hesap);

                    if (!string.IsNullOrWhiteSpace(model.Sifre))
                    {
                        var token = await _kullaniciYonetici.GeneratePasswordResetTokenAsync(hesap);
                        await _kullaniciYonetici.ResetPasswordAsync(hesap, token, model.Sifre);
                    }
                }
            }

            TempData["Mesaj"] = "Veteriner güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Veteriner/Sil/5
        public async Task<IActionResult> Sil(int id)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null)
            {
                return NotFound();
            }

            ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.VeterinerId == id);
            return View(vet);
        }

        // POST: /Veteriner/Sil/5
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.CalismaSaatleri)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null)
            {
                return NotFound();
            }

            if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
            {
                TempData["Hata"] = "Bu veterinere ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            string? hesapId = vet.KullaniciId;

            // calisma saatleri cascade ile, hizmet baglantilari ara tablodan otomatik silinir
            _db.Veterinerler.Remove(vet);
            await _db.SaveChangesAsync();

            // veterinerin giris hesabini da siliyoruz
            if (hesapId != null)
            {
                var hesap = await _kullaniciYonetici.FindByIdAsync(hesapId);
                if (hesap != null)
                {
                    await _kullaniciYonetici.DeleteAsync(hesap);
                }
            }

            TempData["Mesaj"] = "Veteriner silindi.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- CALISMA SAATLERI ----------------

        // GET: /Veteriner/CalismaSaatleri/5
        public async Task<IActionResult> CalismaSaatleri(int id)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.CalismaSaatleri)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null)
            {
                return NotFound();
            }

            ViewBag.YeniSaat = new CalismaSaati
            {
                VeterinerId = vet.Id,
                Gun = DayOfWeek.Monday,
                BaslangicSaati = vet.Klinik?.AcilisSaati ?? new TimeSpan(9, 0, 0),
                BitisSaati = vet.Klinik?.KapanisSaati ?? new TimeSpan(17, 0, 0)
            };

            return View(vet);
        }

        // POST: /Veteriner/SaatEkle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaatEkle(CalismaSaati saat)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.CalismaSaatleri)
                .FirstOrDefaultAsync(v => v.Id == saat.VeterinerId);

            if (vet == null)
            {
                return NotFound();
            }

            string? hata = null;

            if (saat.BitisSaati <= saat.BaslangicSaati)
            {
                hata = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
            }
            else if (vet.Klinik != null && (saat.BaslangicSaati < vet.Klinik.AcilisSaati || saat.BitisSaati > vet.Klinik.KapanisSaati))
            {
                hata = "Çalışma saati kliniğin açık olduğu saatler (" +
                       vet.Klinik.AcilisSaati.ToString(@"hh\:mm") + " - " +
                       vet.Klinik.KapanisSaati.ToString(@"hh\:mm") + ") içinde olmalıdır.";
            }
            else
            {
                // ayni gun icinde cakisan baska bir aralik var mi
                // iki aralik cakisir: yeniBaslangic < eskiBitis VE eskiBaslangic < yeniBitis
                bool cakisiyor = vet.CalismaSaatleri.Any(c =>
                    c.Gun == saat.Gun &&
                    saat.BaslangicSaati < c.BitisSaati &&
                    c.BaslangicSaati < saat.BitisSaati);

                if (cakisiyor)
                {
                    hata = "Bu gün için girilen saat, mevcut bir çalışma aralığıyla çakışıyor.";
                }
            }

            if (hata != null)
            {
                TempData["Hata"] = hata;
            }
            else
            {
                _db.CalismaSaatleri.Add(saat);
                await _db.SaveChangesAsync();
                TempData["Mesaj"] = "Çalışma saati eklendi.";
            }

            return RedirectToAction(nameof(CalismaSaatleri), new { id = saat.VeterinerId });
        }

        // POST: /Veteriner/SaatSil/3
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaatSil(int id)
        {
            var saat = await _db.CalismaSaatleri.FindAsync(id);
            if (saat == null)
            {
                return NotFound();
            }

            int vetId = saat.VeterinerId;
            _db.CalismaSaatleri.Remove(saat);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Çalışma saati silindi.";
            return RedirectToAction(nameof(CalismaSaatleri), new { id = vetId });
        }

        // ---------------- YARDIMCI METOTLAR ----------------

        private void FormListeleriniHazirla()
        {
            ViewBag.Klinikler = new SelectList(_db.Klinikler.OrderBy(k => k.Ad), "Id", "Ad");
            ViewBag.TumHizmetler = _db.Hizmetler.Include(h => h.Klinik).OrderBy(h => h.Ad).ToList();
        }

        // secilen klinik var mi, secilen hizmetler o klinige mi ait
        private void HizmetKontrolu(VeterinerFormViewModel model)
        {
            if (!_db.Klinikler.Any(k => k.Id == model.KlinikId))
            {
                ModelState.AddModelError("KlinikId", "Lütfen bir klinik seçin");
                return;
            }

            if (model.SeciliHizmetler.Count == 0)
            {
                ModelState.AddModelError("SeciliHizmetler", "En az bir hizmet seçilmelidir");
                return;
            }

            int baskaKlinikHizmeti = _db.Hizmetler
                .Count(h => model.SeciliHizmetler.Contains(h.Id) && h.KlinikId != model.KlinikId);

            if (baskaKlinikHizmeti > 0)
            {
                ModelState.AddModelError("SeciliHizmetler", "Sadece seçilen kliniğin hizmetleri seçilebilir");
            }
        }
    }
}
