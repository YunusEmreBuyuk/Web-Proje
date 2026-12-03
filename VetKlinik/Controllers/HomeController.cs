using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    public class HomeController : Controller
    {
        private readonly VeritabaniContext _db;

        public HomeController(VeritabaniContext db)
        {
            _db = db;
        }

        public IActionResult Index()
        {
            // ana sayfada hizmetleri veritabanindan cekip gosteriyoruz
            var hizmetler = _db.Hizmetler.OrderBy(h => h.Ad).ToList();
            ViewBag.VeterinerSayisi = _db.Veterinerler.Count();
            return View(hizmetler);
        }

        public IActionResult Hakkimizda()
        {
            return View();
        }

        public IActionResult Error()
        {
            var hata = new ErrorViewModel();
            hata.RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            return View(hata);
        }
    }
}
