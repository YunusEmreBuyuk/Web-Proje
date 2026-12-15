using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    // admin: kayitli kullanicilari gorme ve silme
    [Authorize(Roles = Roller.Admin)]
    public class KullaniciController : Controller
    {
        private readonly VeritabaniContext _db;
        private readonly UserManager<Kullanici> _kullaniciYonetici;

        public KullaniciController(VeritabaniContext db, UserManager<Kullanici> kullaniciYonetici)
        {
            _db = db;
            _kullaniciYonetici = kullaniciYonetici;
        }

        // listede gosterilecek satir
        public class KullaniciSatiri
        {
            public string Id { get; set; } = "";
            public string AdSoyad { get; set; } = "";
            public string? Email { get; set; }
            public string? Telefon { get; set; }
            public List<string> Roller { get; set; } = new List<string>();
            public int HayvanSayisi { get; set; }
        }

        // GET: /Kullanici?rol=Uye
        public async Task<IActionResult> Index(string? rol)
        {
            // kullanici id -> rol adlari (LINQ join)
            var rolListesi = await (from ur in _db.UserRoles
                                    join r in _db.Roles on ur.RoleId equals r.Id
                                    select new { ur.UserId, r.Name })
                                   .ToListAsync();

            var hayvanSayilari = await _db.EvcilHayvanlar
                .GroupBy(e => e.SahipId)
                .Select(g => new { SahipId = g.Key, Sayi = g.Count() })
                .ToDictionaryAsync(x => x.SahipId, x => x.Sayi);

            var kullanicilar = await _db.Users.OrderBy(u => u.AdSoyad).ToListAsync();

            var satirlar = kullanicilar.Select(u => new KullaniciSatiri
            {
                Id = u.Id,
                AdSoyad = u.AdSoyad,
                Email = u.Email,
                Telefon = u.PhoneNumber,
                Roller = rolListesi.Where(x => x.UserId == u.Id).Select(x => x.Name ?? "").ToList(),
                HayvanSayisi = hayvanSayilari.ContainsKey(u.Id) ? hayvanSayilari[u.Id] : 0
            }).ToList();

            if (!string.IsNullOrEmpty(rol))
            {
                satirlar = satirlar.Where(s => s.Roller.Contains(rol)).ToList();
            }

            ViewBag.SeciliRol = rol;
            ViewBag.BenimId = _kullaniciYonetici.GetUserId(User);
            return View(satirlar);
        }

        // GET: /Kullanici/Sil/abc-123
        public async Task<IActionResult> Sil(string id)
        {
            var kullanici = await _kullaniciYonetici.FindByIdAsync(id);
            if (kullanici == null)
            {
                return NotFound();
            }

            string? engel = await SilmeEngeli(kullanici);
            if (engel != null)
            {
                TempData["Hata"] = engel;
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Roller = await _kullaniciYonetici.GetRolesAsync(kullanici);
            ViewBag.HayvanSayisi = await _db.EvcilHayvanlar.CountAsync(e => e.SahipId == id);
            return View(kullanici);
        }

        // POST: /Kullanici/Sil/abc-123
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(string id)
        {
            var kullanici = await _kullaniciYonetici.FindByIdAsync(id);
            if (kullanici == null)
            {
                return NotFound();
            }

            string? engel = await SilmeEngeli(kullanici);
            if (engel != null)
            {
                TempData["Hata"] = engel;
                return RedirectToAction(nameof(Index));
            }

            // uyenin hayvanlari, asi kayitlari ve randevulari cascade ile silinir
            var sonuc = await _kullaniciYonetici.DeleteAsync(kullanici);
            if (sonuc.Succeeded)
            {
                TempData["Mesaj"] = kullanici.Email + " hesabı silindi.";
            }
            else
            {
                TempData["Hata"] = "Hesap silinemedi: " + string.Join(", ", sonuc.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(Index));
        }

        // silinmesine izin verilmeyen durumlar
        private async Task<string?> SilmeEngeli(Kullanici kullanici)
        {
            if (kullanici.Id == _kullaniciYonetici.GetUserId(User))
            {
                return "Giriş yaptığınız kendi hesabınızı silemezsiniz.";
            }

            if (await _kullaniciYonetici.IsInRoleAsync(kullanici, Roller.Admin))
            {
                var adminler = await _kullaniciYonetici.GetUsersInRoleAsync(Roller.Admin);
                if (adminler.Count <= 1)
                {
                    return "Sistemdeki son admin hesabı silinemez.";
                }
            }

            // veteriner hesaplari veteriner kaydiyla birlikte Veterinerler sayfasindan silinmeli
            if (await _db.Veterinerler.AnyAsync(v => v.KullaniciId == kullanici.Id))
            {
                return "Bu hesap bir veterinere bağlı. Veterineri Yönetim > Veterinerler sayfasından silin; hesabı da birlikte silinir.";
            }

            return null;
        }
    }
}
