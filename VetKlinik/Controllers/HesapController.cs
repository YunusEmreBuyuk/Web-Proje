using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    public class HesapController : Controller
    {
        private readonly UserManager<Kullanici> _kullaniciYonetici;
        private readonly SignInManager<Kullanici> _girisYonetici;

        public HesapController(UserManager<Kullanici> kullaniciYonetici, SignInManager<Kullanici> girisYonetici)
        {
            _kullaniciYonetici = kullaniciYonetici;
            _girisYonetici = girisYonetici;
        }

        [HttpGet]
        public IActionResult Kayit()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kayit(KayitViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var kullanici = new Kullanici
            {
                UserName = model.Email,
                Email = model.Email,
                AdSoyad = model.AdSoyad,
                PhoneNumber = model.Telefon
            };

            var sonuc = await _kullaniciYonetici.CreateAsync(kullanici, model.Sifre);

            if (sonuc.Succeeded)
            {
                // kayit olan herkes uye rolunde baslar
                await _kullaniciYonetici.AddToRoleAsync(kullanici, Roller.Uye);
                await _girisYonetici.SignInAsync(kullanici, isPersistent: false);

                TempData["Mesaj"] = "Kaydınız oluşturuldu, hoş geldiniz!";
                return RedirectToAction("Index", "Home");
            }

            // identity'den gelen hatalari (ornek: e-posta zaten kayitli) forma yaz
            foreach (var hata in sonuc.Errors)
            {
                if (hata.Code == "DuplicateUserName" || hata.Code == "DuplicateEmail")
                {
                    ModelState.AddModelError("Email", "Bu e-posta adresi zaten kayıtlı");
                }
                else
                {
                    ModelState.AddModelError("", hata.Description);
                }
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Giris(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var sonuc = await _girisYonetici.PasswordSignInAsync(model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

            if (!sonuc.Succeeded)
            {
                ModelState.AddModelError("", "E-posta veya şifre hatalı");
                return View(model);
            }

            // sadece kendi sitemizin adreslerine geri donuyoruz (baska siteye yonlendirme acigi olmasin)
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _girisYonetici.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult ErisimEngellendi()
        {
            return View();
        }

        // ---------------- MCP ANAHTARI ----------------

        // GET: /Hesap/McpAnahtari
        [Authorize]
        public async Task<IActionResult> McpAnahtari()
        {
            var kullanici = await _kullaniciYonetici.GetUserAsync(User);
            if (kullanici == null)
            {
                return NotFound();
            }

            ViewBag.AnahtarVar = kullanici.McpAnahtarHash != null;
            ViewBag.AnahtarTarihi = kullanici.McpAnahtarTarihi;
            ViewBag.McpAdresi = Request.Scheme + "://" + Request.Host + "/mcp";
            return View();
        }

        // POST: /Hesap/McpAnahtariOlustur
        // yeni anahtar uretir, eskisi gecersiz olur
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> McpAnahtariOlustur()
        {
            var kullanici = await _kullaniciYonetici.GetUserAsync(User);
            if (kullanici == null)
            {
                return NotFound();
            }

            string anahtar = Mcp.McpAnahtari.Olustur();

            // veritabanina sadece ozeti yaziliyor, anahtarin kendisi sadece bir kez ekranda gosteriliyor
            kullanici.McpAnahtarHash = Mcp.McpAnahtari.Ozetle(anahtar);
            kullanici.McpAnahtarTarihi = DateTime.Now;
            await _kullaniciYonetici.UpdateAsync(kullanici);

            TempData["YeniAnahtar"] = anahtar;
            return RedirectToAction(nameof(McpAnahtari));
        }

        // POST: /Hesap/McpAnahtariSil
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> McpAnahtariSil()
        {
            var kullanici = await _kullaniciYonetici.GetUserAsync(User);
            if (kullanici == null)
            {
                return NotFound();
            }

            kullanici.McpAnahtarHash = null;
            kullanici.McpAnahtarTarihi = null;
            await _kullaniciYonetici.UpdateAsync(kullanici);

            TempData["Mesaj"] = "MCP anahtarı silindi. Bu anahtarı kullanan istemciler artık bağlanamaz.";
            return RedirectToAction(nameof(McpAnahtari));
        }
    }
}
