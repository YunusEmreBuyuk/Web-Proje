using VetKlinik.Models;

namespace VetKlinik.Data
{
    // veritabani bossa test icin ornek klinik, hizmet ve veteriner ekliyor
    public static class BaslangicVerileri
    {
        public static void Ekle(VeritabaniContext db)
        {
            if (db.Klinikler.Any())
            {
                return; // daha once eklenmis
            }

            var klinik = new Klinik
            {
                Ad = "VetKlinik Serdivan",
                Adres = "Serdivan / Sakarya",
                Telefon = "0264 000 00 00",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(18, 0, 0)
            };
            db.Klinikler.Add(klinik);

            var muayene = new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 750, Klinik = klinik };
            var asi = new Hizmet { Ad = "Aşı", SureDakika = 15, Ucret = 500, Klinik = klinik };
            var kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 4500, Klinik = klinik };
            var disTemizligi = new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 2000, Klinik = klinik };
            var tiras = new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 900, Klinik = klinik };
            db.Hizmetler.AddRange(muayene, asi, kisirlastirma, disTemizligi, tiras);

            var vet1 = new Veteriner
            {
                AdSoyad = "Ayşe Yılmaz",
                UzmanlikAlani = "Küçük hayvan, Dermatoloji",
                Email = "ayse.yilmaz@vetklinik.com",
                Klinik = klinik
            };
            vet1.Hizmetler.Add(muayene);
            vet1.Hizmetler.Add(asi);
            vet1.Hizmetler.Add(tiras);

            var vet2 = new Veteriner
            {
                AdSoyad = "Mehmet Kaya",
                UzmanlikAlani = "Cerrahi, Küçük hayvan",
                Email = "mehmet.kaya@vetklinik.com",
                Klinik = klinik
            };
            vet2.Hizmetler.Add(muayene);
            vet2.Hizmetler.Add(kisirlastirma);
            vet2.Hizmetler.Add(disTemizligi);

            var vet3 = new Veteriner
            {
                AdSoyad = "Zeynep Demir",
                UzmanlikAlani = "Egzotik hayvan",
                Email = "zeynep.demir@vetklinik.com",
                Klinik = klinik
            };
            vet3.Hizmetler.Add(muayene);
            vet3.Hizmetler.Add(asi);

            db.Veterinerler.AddRange(vet1, vet2, vet3);

            // hafta ici calisma saatleri
            for (int i = 1; i <= 5; i++)
            {
                var gun = (DayOfWeek)i; // 1 = pazartesi, 5 = cuma

                vet1.CalismaSaatleri.Add(new CalismaSaati { Gun = gun, BaslangicSaati = new TimeSpan(9, 0, 0), BitisSaati = new TimeSpan(17, 0, 0) });
                vet2.CalismaSaatleri.Add(new CalismaSaati { Gun = gun, BaslangicSaati = new TimeSpan(10, 0, 0), BitisSaati = new TimeSpan(18, 0, 0) });
            }

            // zeynep hanim sadece sali ve persembe
            vet3.CalismaSaatleri.Add(new CalismaSaati { Gun = DayOfWeek.Tuesday, BaslangicSaati = new TimeSpan(9, 0, 0), BitisSaati = new TimeSpan(13, 0, 0) });
            vet3.CalismaSaatleri.Add(new CalismaSaati { Gun = DayOfWeek.Thursday, BaslangicSaati = new TimeSpan(9, 0, 0), BitisSaati = new TimeSpan(13, 0, 0) });

            db.SaveChanges();
        }
    }
}
