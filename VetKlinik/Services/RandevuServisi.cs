using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services
{
    // randevu ile ilgili butun is kurallari burada.
    // MVC sayfalari, REST API ve MCP araclari hep bu sinifi kullanacak,
    // boylece kurallar tek yerde yazilmis oluyor
    public class RandevuServisi
    {
        private readonly VeritabaniContext _db;

        // bos saatleri 15 dakikalik araliklarla listeliyoruz
        public const int SaatAraligiDakika = 15;

        // en fazla kac gun sonrasina randevu alinabilir
        public const int MaksimumGun = 60;

        public RandevuServisi(VeritabaniContext db)
        {
            _db = db;
        }

        // bekleyen ve onaylanan randevular saati doldurur, reddedilen/iptal edilen doldurmaz
        public static bool AktifMi(RandevuDurumu durum)
        {
            return durum == RandevuDurumu.Bekliyor || durum == RandevuDurumu.Onaylandi;
        }

        // iki zaman araligi cakisiyor mu?
        // [bas1, bit1) ile [bas2, bit2) cakisir: bas1 < bit2 VE bas2 < bit1
        // ornek: 10:00-10:30 ile 10:30-11:00 cakismaz (biri bitince oburu basliyor)
        public static bool Cakisiyor(DateTime bas1, DateTime bit1, DateTime bas2, DateTime bit2)
        {
            return bas1 < bit2 && bas2 < bit1;
        }

        // ---------------- UYGUN SAATLER ----------------

        // secilen gun ve hizmet icin bos olan veteriner + saatleri getirir
        public async Task<List<UygunSaat>> UygunSaatleriGetir(int hizmetId, DateTime tarih, int? veterinerId = null)
        {
            var liste = new List<UygunSaat>();

            var hizmet = await _db.Hizmetler
                .Include(h => h.Veterinerler)
                    .ThenInclude(v => v.CalismaSaatleri)
                .FirstOrDefaultAsync(h => h.Id == hizmetId);

            if (hizmet == null)
            {
                return liste;
            }

            DateTime gun = tarih.Date;
            if (gun < DateTime.Today || gun > DateTime.Today.AddDays(MaksimumGun))
            {
                return liste;
            }

            var veterinerler = hizmet.Veterinerler.ToList();
            if (veterinerId != null)
            {
                veterinerler = veterinerler.Where(v => v.Id == veterinerId).ToList();
            }

            var dolu = await GununRandevulari(veterinerler.Select(v => v.Id).ToList(), gun);

            foreach (var vet in veterinerler.OrderBy(v => v.AdSoyad))
            {
                var gunlukSaatler = vet.CalismaSaatleri
                    .Where(c => c.Gun == gun.DayOfWeek)
                    .OrderBy(c => c.BaslangicSaati);

                foreach (var calisma in gunlukSaatler)
                {
                    DateTime bas = gun + calisma.BaslangicSaati;
                    DateTime mesaiBitis = gun + calisma.BitisSaati;

                    // hizmet suresi mesai bitmeden tamamlanmali
                    while (bas.AddMinutes(hizmet.SureDakika) <= mesaiBitis)
                    {
                        DateTime bit = bas.AddMinutes(hizmet.SureDakika);

                        bool gecmis = bas <= DateTime.Now;
                        bool doluMu = dolu.Any(r => r.VeterinerId == vet.Id && Cakisiyor(bas, bit, r.Tarih, r.BitisTarihi));

                        if (!gecmis && !doluMu)
                        {
                            liste.Add(new UygunSaat
                            {
                                VeterinerId = vet.Id,
                                VeterinerAdi = vet.AdSoyad,
                                Saat = bas.ToString("HH:mm")
                            });
                        }

                        bas = bas.AddMinutes(SaatAraligiDakika);
                    }
                }
            }

            return liste;
        }

        // ---------------- RANDEVU OLUSTUR ----------------

        public async Task<RandevuSonucu> RandevuOlustur(string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime tarih)
        {
            // saniyeleri temizle
            tarih = new DateTime(tarih.Year, tarih.Month, tarih.Day, tarih.Hour, tarih.Minute, 0);

            // 1) tarih kontrolu
            if (tarih <= DateTime.Now)
            {
                return RandevuSonucu.Hata("Geçmiş bir tarih veya saate randevu alınamaz.");
            }
            if (tarih.Date > DateTime.Today.AddDays(MaksimumGun))
            {
                return RandevuSonucu.Hata("En fazla " + MaksimumGun + " gün sonrasına randevu alınabilir.");
            }

            // 2) hayvan bu kullanicinin mi
            var hayvan = await _db.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId);
            if (hayvan == null)
            {
                return RandevuSonucu.Hata("Evcil hayvan bulunamadı.");
            }

            // 3) hizmet ve veteriner var mi, veteriner bu hizmeti veriyor mu
            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return RandevuSonucu.Hata("Hizmet bulunamadı.");
            }

            var vet = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.CalismaSaatleri)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);
            if (vet == null)
            {
                return RandevuSonucu.Hata("Veteriner bulunamadı.");
            }
            if (!vet.Hizmetler.Any(h => h.Id == hizmetId))
            {
                return RandevuSonucu.Hata(vet.AdSoyad + " '" + hizmet.Ad + "' hizmetini vermiyor.");
            }

            // 4, 5, 6) calisma saati, veteriner cakismasi, hayvan cakismasi
            string? zamanHatasi = await ZamanKontrolu(vet, hizmet, hayvan.Id, hayvan.Ad, tarih, null);
            if (zamanHatasi != null)
            {
                return RandevuSonucu.Hata(zamanHatasi);
            }

            // her sey tamam, randevu "Bekliyor" olarak olusuyor
            var randevu = new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                HizmetId = hizmet.Id,
                VeterinerId = vet.Id,
                Tarih = tarih,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturulmaTarihi = DateTime.Now
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();

            return RandevuSonucu.Tamam("Randevu talebiniz alındı. Veteriner onayladığında durumu 'Onaylandı' olacaktır.", randevu);
        }

        // ---------------- IPTAL ----------------

        public async Task<RandevuSonucu> UyeIptalEt(string kullaniciId, int randevuId)
        {
            // sadece kendi hayvaninin randevusunu iptal edebilir
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == kullaniciId);

            if (randevu == null)
            {
                return RandevuSonucu.Hata("Randevu bulunamadı.");
            }
            if (!AktifMi(randevu.Durum))
            {
                return RandevuSonucu.Hata("Bu randevu zaten " + DurumMetni(randevu.Durum).ToLower() + " durumunda.");
            }
            if (randevu.Tarih <= DateTime.Now)
            {
                return RandevuSonucu.Hata("Geçmiş randevu iptal edilemez.");
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _db.SaveChangesAsync();

            return RandevuSonucu.Tamam("Randevu iptal edildi.", randevu);
        }

        // ---------------- VETERINER / ADMIN ISLEMLERI ----------------

        // admin butun randevulari, veteriner sadece kendisine alinan randevulari gorebilir
        public IQueryable<Randevu> YonetilebilirRandevular(string kullaniciId, bool admin)
        {
            var sorgu = _db.Randevular.AsQueryable();

            if (!admin)
            {
                sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
            }

            return sorgu;
        }

        // onay: sadece "Bekliyor" durumundaki gelecek randevular onaylanabilir
        public async Task<RandevuSonucu> Onayla(int randevuId, string kullaniciId, bool admin)
        {
            var randevu = await YonetilebilirRandevular(kullaniciId, admin)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu == null)
            {
                return RandevuSonucu.Hata("Randevu bulunamadı.");
            }
            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return RandevuSonucu.Hata("Sadece 'Bekliyor' durumundaki randevular onaylanabilir. Bu randevu: " + DurumMetni(randevu.Durum));
            }
            if (randevu.Tarih <= DateTime.Now)
            {
                return RandevuSonucu.Hata("Saati geçmiş bir randevu onaylanamaz.");
            }

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _db.SaveChangesAsync();

            return RandevuSonucu.Tamam("Randevu onaylandı.", randevu);
        }

        public async Task<RandevuSonucu> Reddet(int randevuId, string kullaniciId, bool admin)
        {
            var randevu = await YonetilebilirRandevular(kullaniciId, admin)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu == null)
            {
                return RandevuSonucu.Hata("Randevu bulunamadı.");
            }
            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return RandevuSonucu.Hata("Sadece 'Bekliyor' durumundaki randevular reddedilebilir. Bu randevu: " + DurumMetni(randevu.Durum));
            }

            // reddedilen randevu saati bosaltir (AktifMi false doner)
            randevu.Durum = RandevuDurumu.Reddedildi;
            await _db.SaveChangesAsync();

            return RandevuSonucu.Tamam("Randevu reddedildi.", randevu);
        }

        // randevuyu tamamla ve muayene notunu kaydet (tamamlanmis randevunun notu da guncellenebilir)
        public async Task<RandevuSonucu> Tamamla(int randevuId, string kullaniciId, bool admin, string muayeneNotu)
        {
            var randevu = await YonetilebilirRandevular(kullaniciId, admin)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu == null)
            {
                return RandevuSonucu.Hata("Randevu bulunamadı.");
            }
            if (string.IsNullOrWhiteSpace(muayeneNotu))
            {
                return RandevuSonucu.Hata("Muayene notu boş bırakılamaz.");
            }
            if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            {
                return RandevuSonucu.Hata("Sadece onaylanmış randevular tamamlanabilir. Bu randevu: " + DurumMetni(randevu.Durum));
            }
            // randevu gunu gelmeden muayene yapilmis olamaz
            if (randevu.Tarih.Date > DateTime.Today)
            {
                return RandevuSonucu.Hata("Randevu günü gelmeden muayene notu girilemez (" + randevu.Tarih.ToString("dd.MM.yyyy") + ").");
            }

            randevu.Durum = RandevuDurumu.Tamamlandi;
            randevu.MuayeneNotu = muayeneNotu.Trim();
            await _db.SaveChangesAsync();

            return RandevuSonucu.Tamam("Muayene notu kaydedildi, randevu tamamlandı.", randevu);
        }

        // ---------------- ADMIN: RANDEVU DUZENLE / SIL ----------------

        // admin randevunun veterinerini, tarihini ve saatini degistirebilir.
        // yeni zaman, randevu olusturmadaki kurallarin aynisindan geciyor (randevunun kendisi haric)
        public async Task<RandevuSonucu> RandevuGuncelle(int randevuId, int veterinerId, DateTime tarih)
        {
            tarih = new DateTime(tarih.Year, tarih.Month, tarih.Day, tarih.Hour, tarih.Minute, 0);

            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu == null)
            {
                return RandevuSonucu.Hata("Randevu bulunamadı.");
            }
            if (!AktifMi(randevu.Durum))
            {
                return RandevuSonucu.Hata("Sadece 'Bekliyor' veya 'Onaylandı' durumundaki randevular düzenlenebilir. Bu randevu: " + DurumMetni(randevu.Durum));
            }
            if (tarih <= DateTime.Now)
            {
                return RandevuSonucu.Hata("Randevu geçmiş bir tarih veya saate taşınamaz.");
            }
            if (tarih.Date > DateTime.Today.AddDays(MaksimumGun))
            {
                return RandevuSonucu.Hata("En fazla " + MaksimumGun + " gün sonrasına randevu verilebilir.");
            }

            var vet = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.CalismaSaatleri)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);
            if (vet == null)
            {
                return RandevuSonucu.Hata("Veteriner bulunamadı.");
            }
            if (!vet.Hizmetler.Any(h => h.Id == randevu.HizmetId))
            {
                return RandevuSonucu.Hata(vet.AdSoyad + " '" + randevu.Hizmet!.Ad + "' hizmetini vermiyor.");
            }

            // sure olarak randevuda kayitli sureyi kullaniyoruz (hizmetin suresi sonradan degismis olabilir)
            var hizmet = new Hizmet { Ad = randevu.Hizmet!.Ad, SureDakika = randevu.SureDakika };

            string? hata = await ZamanKontrolu(vet, hizmet, randevu.EvcilHayvanId, randevu.EvcilHayvan!.Ad, tarih, randevu.Id);
            if (hata != null)
            {
                return RandevuSonucu.Hata(hata);
            }

            // veteriner ya da saat degisti: onayli randevu tekrar onaya duser
            bool degisti = randevu.VeterinerId != vet.Id || randevu.Tarih != tarih;
            randevu.VeterinerId = vet.Id;
            randevu.Tarih = tarih;
            if (degisti && randevu.Durum == RandevuDurumu.Onaylandi)
            {
                randevu.Durum = RandevuDurumu.Bekliyor;
            }

            await _db.SaveChangesAsync();

            string mesaj = "Randevu güncellendi.";
            if (degisti && randevu.Durum == RandevuDurumu.Bekliyor)
            {
                mesaj += " Saat veya veteriner değiştiği için randevu tekrar onay bekliyor.";
            }
            return RandevuSonucu.Tamam(mesaj, randevu);
        }

        public async Task<RandevuSonucu> RandevuSil(int randevuId)
        {
            var randevu = await _db.Randevular.FindAsync(randevuId);
            if (randevu == null)
            {
                return RandevuSonucu.Hata("Randevu bulunamadı.");
            }

            _db.Randevular.Remove(randevu);
            await _db.SaveChangesAsync();

            return RandevuSonucu.Tamam("Randevu silindi.");
        }

        // ---------------- YARDIMCI ----------------

        // randevu olustururken ve duzenlerken ortak zaman kontrolleri.
        // haricRandevuId: duzenlemede randevunun kendisiyle cakisma sayilmasin diye
        private async Task<string?> ZamanKontrolu(Veteriner vet, Hizmet hizmet, int hayvanId, string hayvanAdi, DateTime tarih, int? haricRandevuId)
        {
            DateTime gun = tarih.Date;
            DateTime bitis = tarih.AddMinutes(hizmet.SureDakika);

            // veterinerin calisma saatleri icinde mi (hizmetin tamami sigmali)
            var oGunkuSaatler = vet.CalismaSaatleri.Where(c => c.Gun == tarih.DayOfWeek).ToList();
            if (oGunkuSaatler.Count == 0)
            {
                return vet.AdSoyad + " " + Gunler.TurkceAd(tarih.DayOfWeek) + " günleri çalışmıyor.";
            }

            bool mesaiIcinde = oGunkuSaatler.Any(c => gun + c.BaslangicSaati <= tarih && bitis <= gun + c.BitisSaati);
            if (!mesaiIcinde)
            {
                string saatler = string.Join(", ", oGunkuSaatler.OrderBy(c => c.BaslangicSaati)
                    .Select(c => c.BaslangicSaati.ToString(@"hh\:mm") + "-" + c.BitisSaati.ToString(@"hh\:mm")));

                return vet.AdSoyad + " o gün " + saatler + " saatleri arasında çalışıyor. " +
                    hizmet.Ad + " " + hizmet.SureDakika + " dakika sürdüğü için " + tarih.ToString("HH:mm") +
                    " - " + bitis.ToString("HH:mm") + " aralığı çalışma saatine sığmıyor.";
            }

            // veterinerin o saatte baska randevusu var mi
            var vetRandevulari = await GununRandevulari(new List<int> { vet.Id }, gun);
            var cakisan = vetRandevulari.FirstOrDefault(r => r.Id != haricRandevuId && Cakisiyor(tarih, bitis, r.Tarih, r.BitisTarihi));
            if (cakisan != null)
            {
                return vet.AdSoyad + " " + cakisan.Tarih.ToString("HH:mm") + " - " +
                    cakisan.BitisTarihi.ToString("HH:mm") + " arasında başka bir randevuda. " +
                    "Seçtiğiniz " + tarih.ToString("HH:mm") + " - " + bitis.ToString("HH:mm") + " aralığı bununla çakışıyor.";
            }

            // ayni hayvanin o saatte baska randevusu var mi
            var hayvaninRandevulari = await _db.Randevular
                .Where(r => r.EvcilHayvanId == hayvanId && r.Tarih >= gun && r.Tarih < gun.AddDays(1))
                .ToListAsync();

            if (hayvaninRandevulari.Any(r => r.Id != haricRandevuId && AktifMi(r.Durum) && Cakisiyor(tarih, bitis, r.Tarih, r.BitisTarihi)))
            {
                return hayvanAdi + " için bu saatlerde zaten bir randevu var.";
            }

            return null;
        }

        // verilen veterinerlerin o gunku aktif randevulari
        // (BitisTarihi veritabaninda olmadigi icin cakisma kontrolunu bellekte yapiyoruz)
        private async Task<List<Randevu>> GununRandevulari(List<int> veterinerIdleri, DateTime gun)
        {
            DateTime ertesiGun = gun.AddDays(1);

            return await _db.Randevular
                .Where(r => veterinerIdleri.Contains(r.VeterinerId)
                         && r.Tarih >= gun && r.Tarih < ertesiGun
                         && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
                .ToListAsync();
        }

        public static string DurumMetni(RandevuDurumu durum)
        {
            switch (durum)
            {
                case RandevuDurumu.Bekliyor: return "Bekliyor";
                case RandevuDurumu.Onaylandi: return "Onaylandı";
                case RandevuDurumu.Reddedildi: return "Reddedildi";
                case RandevuDurumu.Tamamlandi: return "Tamamlandı";
                default: return "İptal Edildi";
            }
        }

        public static string DurumRengi(RandevuDurumu durum)
        {
            switch (durum)
            {
                case RandevuDurumu.Bekliyor: return "warning";
                case RandevuDurumu.Onaylandi: return "success";
                case RandevuDurumu.Reddedildi: return "danger";
                case RandevuDurumu.Tamamlandi: return "primary";
                default: return "secondary";
            }
        }
    }
}
