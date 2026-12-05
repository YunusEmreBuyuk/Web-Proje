using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    // bu controller'daki her sayfaya sadece admin girebilir
    [Authorize(Roles = Roller.Admin)]
    public class AdminController : Controller
    {
        private readonly VeritabaniContext _db;

        public AdminController(VeritabaniContext db)
        {
            _db = db;
        }

        public IActionResult Index()
        {
            ViewBag.KlinikSayisi = _db.Klinikler.Count();
            ViewBag.HizmetSayisi = _db.Hizmetler.Count();
            ViewBag.VeterinerSayisi = _db.Veterinerler.Count();
            ViewBag.UyeSayisi = _db.Users.Count();
            ViewBag.HayvanSayisi = _db.EvcilHayvanlar.Count();
            ViewBag.BekleyenRandevu = _db.Randevular.Count(r => r.Durum == RandevuDurumu.Bekliyor);

            return View();
        }
    }
}
