using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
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
