using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data
{
    // veritabani bossa test icin ornek klinik, hizmet, veteriner ve kullanicilari ekliyor
    public static class BaslangicVerileri
    {
        // odevde istenen admin hesabi
        private const string AdminEmail = "b241210049@sakarya.edu.tr";
        private const string AdminSifre = "sau";

        // ornek veterinerlerin giris sifresi
        private const string VeterinerSifre = "sau";

        public static async Task EkleAsync(IServiceProvider servisler)
        {
            var db = servisler.GetRequiredService<VeritabaniContext>();
            var kullaniciYonetici = servisler.GetRequiredService<UserManager<Kullanici>>();
            var rolYonetici = servisler.GetRequiredService<RoleManager<IdentityRole>>();

            KlinikVerileriniEkle(db);
            await RolleriEkleAsync(rolYonetici);
            await AdminEkleAsync(kullaniciYonetici);
            await VeterinerHesaplariniEkleAsync(db, kullaniciYonetici);
        }

        private static async Task RolleriEkleAsync(RoleManager<IdentityRole> rolYonetici)
        {
            string[] roller = { Roller.Admin, Roller.Veteriner, Roller.Uye };

            foreach (var rol in roller)
            {
                if (!await rolYonetici.RoleExistsAsync(rol))
                {
                    await rolYonetici.CreateAsync(new IdentityRole(rol));
                }
            }
        }

        private static async Task AdminEkleAsync(UserManager<Kullanici> kullaniciYonetici)
        {
            var admin = await kullaniciYonetici.FindByEmailAsync(AdminEmail);
            if (admin != null)
            {
                return;
            }

            admin = new Kullanici
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                AdSoyad = "Yunus Emre Büyük",
                EmailConfirmed = true
            };

            var sonuc = await kullaniciYonetici.CreateAsync(admin, AdminSifre);
            if (sonuc.Succeeded)
            {
                await kullaniciYonetici.AddToRoleAsync(admin, Roller.Admin);
            }
        }

        // hesabi olmayan veterinerlere giris hesabi acip Veteriner rolu veriyoruz
        private static async Task VeterinerHesaplariniEkleAsync(VeritabaniContext db, UserManager<Kullanici> kullaniciYonetici)
        {
            var hesapsizVeterinerler = await db.Veterinerler
                .Where(v => v.KullaniciId == null && v.Email != null)
                .ToListAsync();

            foreach (var vet in hesapsizVeterinerler)
            {
                var hesap = await kullaniciYonetici.FindByEmailAsync(vet.Email!);

                if (hesap == null)
                {
                    hesap = new Kullanici
                    {
                        UserName = vet.Email,
                        Email = vet.Email,
                        AdSoyad = vet.AdSoyad,
                        EmailConfirmed = true
                    };

                    var sonuc = await kullaniciYonetici.CreateAsync(hesap, VeterinerSifre);
                    if (!sonuc.Succeeded)
                    {
                        continue;
                    }
                }

                if (!await kullaniciYonetici.IsInRoleAsync(hesap, Roller.Veteriner))
                {
                    await kullaniciYonetici.AddToRoleAsync(hesap, Roller.Veteriner);
                }

                vet.KullaniciId = hesap.Id;
            }

            await db.SaveChangesAsync();
        }

        private static void KlinikVerileriniEkle(VeritabaniContext db)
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
                AdSoyad = "Mehmet Okyay",
                UzmanlikAlani = "Küçük hayvan, Dermatoloji",
                Email = "mehmet.okyay@vetklinik.com",
                Klinik = klinik
            };
            vet1.Hizmetler.Add(muayene);
            vet1.Hizmetler.Add(asi);
            vet1.Hizmetler.Add(tiras);

            var vet2 = new Veteriner
            {
                AdSoyad = "Burakcan Özdağ",
                UzmanlikAlani = "Cerrahi, Küçük hayvan",
                Email = "burakcan.ozdag@vetklinik.com",
                Klinik = klinik
            };
            vet2.Hizmetler.Add(muayene);
            vet2.Hizmetler.Add(kisirlastirma);
            vet2.Hizmetler.Add(disTemizligi);

            var vet3 = new Veteriner
            {
                AdSoyad = "Ensar Yeşil",
                UzmanlikAlani = "Egzotik hayvan",
                Email = "ensar.yesil@vetklinik.com",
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

            // ensar bey sadece sali ve persembe
            vet3.CalismaSaatleri.Add(new CalismaSaati { Gun = DayOfWeek.Tuesday, BaslangicSaati = new TimeSpan(9, 0, 0), BitisSaati = new TimeSpan(13, 0, 0) });
            vet3.CalismaSaatleri.Add(new CalismaSaati { Gun = DayOfWeek.Thursday, BaslangicSaati = new TimeSpan(9, 0, 0), BitisSaati = new TimeSpan(13, 0, 0) });

            db.SaveChanges();
        }
    }
}
