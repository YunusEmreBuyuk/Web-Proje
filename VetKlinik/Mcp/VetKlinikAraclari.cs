using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp
{
    // Yapay zeka asistaninin (VS Code, MCP Inspector vb.) cagirabilecegi araclar.
    // ONEMLI: araclar kendi is kurali yazmiyor, MVC sayfalari ve REST API ile ayni servisleri
    // (RandevuServisi, AsiServisi) cagiriyor. Kurallar tek yerde.
    //
    // "ClaimsPrincipal? kullanici" parametresini SDK otomatik dolduruyor (MCP anahtarinin sahibi).
    // Bu parametre aracin giris semasinda gorunmez, yani asistan baska bir kullanici gibi davranamaz.
    [McpServerToolType]
    public class VetKlinikAraclari
    {
        private static readonly JsonSerializerOptions JsonAyarlari = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // turkce karakterler bozulmasin
            Converters = { new JsonStringEnumConverter() }
        };

        // ---------------- 1) uygun_saatler ----------------
        [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
        [Description("Seçilen hizmet için belirtilen günde boş olan veteriner hekimleri ve randevu saatlerini listeler. Hizmet id'lerini öğrenmek için önce 'hizmetler' aracını kullanın.")]
        public async Task<string> UygunSaatler(
            RandevuServisi randevuServisi,
            VeritabaniContext db,
            [Description("Hizmetin id'si (örnek: 1)")] int hizmetId,
            [Description("Tarih, yyyy-MM-dd biçiminde (örnek: 2026-12-15)")] string tarih)
        {
            if (!TarihCoz(tarih, out DateTime gun))
            {
                return "Tarih anlaşılamadı. Lütfen yyyy-MM-dd biçiminde yazın (örnek: 2026-12-15).";
            }

            var hizmet = await db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return "Bu id ile bir hizmet bulunamadı. 'hizmetler' aracıyla geçerli id'leri görebilirsiniz.";
            }

            if (gun < DateTime.Today)
            {
                return "Geçmiş bir tarih için boş saat aranamaz.";
            }

            // MVC sayfasi ve REST API ile ayni metot
            var saatler = await randevuServisi.UygunSaatleriGetir(hizmetId, gun);

            if (saatler.Count == 0)
            {
                return gun.ToString("dd.MM.yyyy") + " " + Gunler.TurkceAd(gun.DayOfWeek) + " günü '" + hizmet.Ad +
                       "' için boş saat yok. Başka bir gün deneyin.";
            }

            var sonuc = new
            {
                hizmet = hizmet.Ad,
                sureDakika = hizmet.SureDakika,
                ucret = hizmet.Ucret,
                tarih = gun.ToString("yyyy-MM-dd"),
                gun = Gunler.TurkceAd(gun.DayOfWeek),
                hekimler = saatler
                    .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
                    .Select(g => new
                    {
                        veterinerId = g.Key.VeterinerId,
                        veteriner = g.Key.VeterinerAdi,
                        bosSaatler = g.Select(s => s.Saat).ToList()
                    })
                    .ToList()
            };

            return JsonSerializer.Serialize(sonuc, JsonAyarlari);
        }

        // ---------------- 2) asi_takvimi ----------------
        [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
        [Description("Evcil hayvanın geçmiş aşılarını, yaklaşan (30 gün içindeki ve sonraki) aşılarını ve geciken aşılarını döner. Sadece kullanıcının kendi hayvanlarında çalışır.")]
        public async Task<string> AsiTakvimi(
            ClaimsPrincipal? kullanici,
            AsiServisi asiServisi,
            [Description("Evcil hayvanın adı (örnek: Pamuk)")] string hayvanAdi)
        {
            string? kullaniciId = kullanici?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (kullaniciId == null)
            {
                return "Kimlik doğrulanamadı.";
            }

            if (string.IsNullOrWhiteSpace(hayvanAdi))
            {
                return "Lütfen hayvanın adını yazın.";
            }

            // AsiServisi sadece bu kullanicinin gorebildigi hayvanlarda arar
            var takvimler = await asiServisi.AsiTakvimiGetir(hayvanAdi, kullaniciId,
                kullanici!.IsInRole(Roller.Admin), kullanici.IsInRole(Roller.Veteriner));

            if (takvimler.Count == 0)
            {
                // baskasinin hayvani olsa bile "bulunamadi" diyoruz
                return "'" + hayvanAdi + "' adında bir evcil hayvanınız bulunamadı. 'hayvanlarim' aracıyla kayıtlı hayvanlarınızı görebilirsiniz.";
            }

            var sonuc = takvimler.Select(t => new
            {
                hayvan = t.HayvanAdi,
                siradakiAsi = t.YaklasanAsilar
                    .Select(a => new { asi = a.AsiAdi, tarih = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd") })
                    .FirstOrDefault(),
                yaklasanAsilar = t.YaklasanAsilar
                    .Select(a => new { asi = a.AsiAdi, tarih = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd") })
                    .ToList(),
                gecikenAsilar = t.GecikenAsilar
                    .Select(a => new { asi = a.AsiAdi, tarih = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd") })
                    .ToList(),
                yapilanAsilar = t.GecmisAsilar
                    .Select(a => new { asi = a.AsiAdi, tarih = a.YapildigiTarih.ToString("yyyy-MM-dd") })
                    .ToList()
            }).ToList();

            return JsonSerializer.Serialize(sonuc, JsonAyarlari);
        }

        // ---------------- 3) randevu_olustur (veri yazan arac) ----------------
        [McpServerTool(Name = "randevu_olustur")]
        [Description("Kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu talebi oluşturur. Saat dolu, hekimin çalışma saati dışında ya da hizmet süresi sığmıyorsa randevu oluşmaz ve nedeni açıklanır. Önce 'uygun_saatler' ile boş saatlere bakılması önerilir.")]
        public async Task<string> RandevuOlustur(
            ClaimsPrincipal? kullanici,
            RandevuServisi randevuServisi,
            [Description("Evcil hayvanın id'si ('hayvanlarim' aracından)")] int evcilHayvanId,
            [Description("Hizmetin id'si ('hizmetler' aracından)")] int hizmetId,
            [Description("Veteriner hekimin id'si ('uygun_saatler' aracından)")] int veterinerId,
            [Description("Tarih, yyyy-MM-dd biçiminde (örnek: 2026-12-15)")] string tarih,
            [Description("Saat, HH:mm biçiminde (örnek: 10:30)")] string saat)
        {
            string? kullaniciId = kullanici?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (kullaniciId == null)
            {
                return "Kimlik doğrulanamadı.";
            }

            if (!kullanici!.IsInRole(Roller.Uye))
            {
                return "Randevu sadece üye (hayvan sahibi) hesaplarıyla oluşturulabilir.";
            }

            if (!TarihCoz(tarih, out DateTime gun))
            {
                return "Tarih anlaşılamadı. Lütfen yyyy-MM-dd biçiminde yazın (örnek: 2026-12-15).";
            }

            if (!TimeSpan.TryParseExact(saat, @"hh\:mm", CultureInfo.InvariantCulture, out TimeSpan zaman))
            {
                return "Saat anlaşılamadı. Lütfen HH:mm biçiminde yazın (örnek: 10:30).";
            }

            // MVC formu ve POST /api/randevular ile birebir ayni kontroller
            var sonuc = await randevuServisi.RandevuOlustur(kullaniciId, evcilHayvanId, hizmetId, veterinerId, gun + zaman);

            if (!sonuc.Basarili)
            {
                return "Randevu oluşturulamadı: " + sonuc.Mesaj;
            }

            var r = sonuc.Randevu!;
            return "Randevu talebi oluşturuldu (no: " + r.Id + "). Tarih: " + r.Tarih.ToString("dd.MM.yyyy HH:mm") +
                   " - " + r.BitisTarihi.ToString("HH:mm") + ", ücret: " + r.Ucret.ToString("N2") + " TL. " +
                   "Durum: Bekliyor. Veteriner onayladığında kesinleşecek.";
        }

        // ---------------- yardimci araclar (asistan id'leri ogrenebilsin diye) ----------------

        [McpServerTool(Name = "hizmetler", ReadOnly = true)]
        [Description("Klinikteki hizmetleri id, süre ve ücretleriyle listeler.")]
        public async Task<string> Hizmetler(VeritabaniContext db)
        {
            var liste = await db.Hizmetler
                .Include(h => h.Klinik)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            var sonuc = liste.Select(h => new
            {
                id = h.Id,
                ad = h.Ad,
                sureDakika = h.SureDakika,
                ucret = h.Ucret,
                klinik = h.Klinik?.Ad
            });

            return JsonSerializer.Serialize(sonuc, JsonAyarlari);
        }

        [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
        [Description("Kullanıcının kayıtlı evcil hayvanlarını id'leriyle listeler.")]
        public async Task<string> Hayvanlarim(ClaimsPrincipal? kullanici, AsiServisi asiServisi)
        {
            string? kullaniciId = kullanici?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (kullaniciId == null)
            {
                return "Kimlik doğrulanamadı.";
            }

            var hayvanlar = await asiServisi
                .GorulebilirHayvanlar(kullaniciId, kullanici!.IsInRole(Roller.Admin), kullanici.IsInRole(Roller.Veteriner))
                .OrderBy(e => e.Ad)
                .ToListAsync();

            if (hayvanlar.Count == 0)
            {
                return "Kayıtlı evcil hayvanınız yok.";
            }

            var sonuc = hayvanlar.Select(e => new
            {
                id = e.Id,
                ad = e.Ad,
                tur = e.Tur,
                irk = e.Irk,
                yas = e.YasMetni,
                kilo = e.Kilo
            });

            return JsonSerializer.Serialize(sonuc, JsonAyarlari);
        }

        private static bool TarihCoz(string metin, out DateTime tarih)
        {
            return DateTime.TryParseExact(metin?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out tarih);
        }
    }
}
