# VetKlinik - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Öğrenci No:** b241210049
**Ad Soyad:** Yunus Emre Büyük
**Ders Grubu:** 1**-B**
**GitHub:** https://github.com/YunusEmreBuyuk/Web-Proje

---

## 1. Proje Hakkında

VetKlinik, Web Programlama dersi proje ödevi olarak **ASP.NET Core MVC (.NET 10)** ile geliştirilmiş bir veteriner kliniği randevu ve hasta takip sistemidir.

Sistemde:

- Klinikler, çalışma saatleri ve sunulan hizmetler (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım) süre ve ücretleriyle tanımlanır.
- Veteriner hekimler uzmanlık alanları, verebildikleri hizmetler ve haftalık çalışma saatleriyle eklenir.
- Hayvan sahipleri üye olur, birden fazla evcil hayvan (tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf) ve aşı kayıtları ekler.
- Randevu alınırken hekimin çalışma saatleri ve diğer randevuları **hizmet süresi de hesaba katılarak** kontrol edilir; uygun değilse kullanıcıya nedeni gösterilir.
- Randevular "Bekliyor" durumunda oluşur, admin veya ilgili veteriner onaylar ya da reddeder. Tamamlanan randevuya veteriner muayene notu girer.
- Admin randevunun saatini veya hekimini değiştirebilir (aynı kontrollerden geçer, onaylı randevu tekrar onaya düşer) ve randevuyu silebilir.
- Admin kayıtlı kullanıcıları rolleriyle listeler ve silebilir. Kendi hesabı, son admin hesabı ve veterinere bağlı hesaplar buradan silinemez.
- REST API ile veterinerler, uygun hekimler, aşı takvimi ve ciro raporu sorgulanabilir.
- MCP (Model Context Protocol) sunucusu sayesinde bir yapay zekâ asistanı uygulamadaki araçları çağırabilir. Örneğin "Pamuk'un bir sonraki aşısı ne zaman?" sorusunun cevabı doğrudan bu uygulamadan gelir.

## 2. Kullanılan Teknolojiler

| Teknoloji | Kullanım |
|---|---|
| ASP.NET Core MVC (.NET 10) | Web uygulaması |
| Entity Framework Core 10 (Code First, Migration) + SQLite | Veritabanı |
| LINQ | Sorgular, filtreleme ve raporlar |
| ASP.NET Core Identity | Üyelik, giriş, rol bazlı yetkilendirme |
| ModelContextProtocol.AspNetCore 2.4 (MCP C# SDK) | MCP sunucusu |
| Bootstrap 5 (kendi temasıyla), Bootstrap Icons, jQuery, jQuery Validation | Arayüz ve istemci tarafı doğrulama |

## 3. Kurulum ve Çalıştırma

```bash
cd VetKlinik
dotnet tool install --global dotnet-ef   # bir kez
dotnet restore
dotnet run
```

Uygulama `http://localhost:5080` adresinde açılır. Veritabanı (`vetklinik.db`) ilk açılışta migration'larla otomatik oluşur ve örnek veriler (1 klinik, 5 hizmet, 3 veteriner ve çalışma saatleri) eklenir.

Bağlantı dizesinde parola yoktur (SQLite dosyası). Veritabanı dosyası, kullanıcıların yüklediği fotoğraflar ve gizli ayarlar `.gitignore` ile depo dışında tutulur.

### Roller ve Test Hesapları

| Rol | E-posta | Şifre | Yetkiler |
|---|---|---|---|
| Admin | b241210049@sakarya.edu.tr | sau | Klinik, hizmet, veteriner, evcil hayvan ve kullanıcı yönetimi; bütün randevuları onaylama/reddetme, düzenleme ve silme |
| Veteriner | mehmet.okyay@vetklinik.com | sau | Kendi randevularını onaylama/reddetme, muayene notu |
| Veteriner | burakcan.ozdag@vetklinik.com | sau | " |
| Veteriner | ensar.yesil@vetklinik.com | sau | " |
| Üye | (Üye Ol sayfasından) | | Kendi hayvanları, aşı kayıtları ve randevuları |

## 4. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KLINIK ||--o{ HIZMET : sunar
    KLINIK ||--o{ VETERINER : calistirir
    VETERINER }o--o{ HIZMET : "verebilir (VeterinerHizmetleri)"
    VETERINER ||--o{ CALISMA_SAATI : "musait oldugu saatler"
    KULLANICI ||--o{ EVCIL_HAYVAN : sahibi
    KULLANICI |o--o| VETERINER : "giris hesabi"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : sahip
    EVCIL_HAYVAN ||--o{ RANDEVU : icin
    HIZMET ||--o{ RANDEVU : "alinan hizmet"
    VETERINER ||--o{ RANDEVU : "randevunun hekimi"

    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    HIZMET {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    VETERINER {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string Email
        int KlinikId FK
        string KullaniciId FK
    }
    CALISMA_SAATI {
        int Id PK
        int Gun
        time BaslangicSaati
        time BitisSaati
        int VeterinerId FK
    }
    KULLANICI {
        string Id PK
        string AdSoyad
        string Email
        string McpAnahtarHash
    }
    EVCIL_HAYVAN {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string FotografYolu
        string SahipId FK
    }
    ASI_KAYDI {
        int Id PK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
        int EvcilHayvanId FK
    }
    RANDEVU {
        int Id PK
        datetime Tarih
        int SureDakika
        decimal Ucret
        string Durum
        string MuayeneNotu
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
    }
```

**Notlar:**
- `KULLANICI` tablosu ASP.NET Core Identity'nin `AspNetUsers` tablosudur. Roller `AspNetRoles` / `AspNetUserRoles` tablolarında tutulur.
- Veteriner ile hizmet arasında çoka çok ilişki vardır (`VeterinerHizmetleri` ara tablosu).
- Randevuda süre ve ücret ayrıca saklanır. Hizmetin fiyatı sonradan değişirse eski randevular etkilenmez.
- Randevu durumları: `Bekliyor → Onaylandi / Reddedildi`, `Onaylandi → Tamamlandi`. Üye *Bekliyor* veya *Onaylandi* randevuyu iptal edebilir (`IptalEdildi`).
- Randevusu olan hizmet veya veteriner silinemez (`Restrict`). Evcil hayvan silinirse aşı kayıtları ve randevuları da silinir (`Cascade`).

## 5. Proje Yapısı

```
VetKlinik/
├── Controllers/          MVC controller'ları (Home, Hesap, Admin, Klinik, Hizmet, Veteriner,
│   │                     EvcilHayvan, Randevu, RandevuYonetimi, Kullanici)
│   └── Api/              REST API controller'ları
├── Services/             İş kuralları: RandevuServisi, AsiServisi (MVC, API ve MCP ortak kullanır)
├── Mcp/                  MCP araçları ve MCP anahtarı doğrulaması
├── Models/               Entity sınıfları
├── ViewModels/           Form modelleri
├── Dtos/                 API'nin döndürdüğü DTO sınıfları
├── Data/                 DbContext ve başlangıç verileri
├── Migrations/           EF Core migration'ları
└── Views/                Razor sayfaları
```

**İş kuralları tek yerde:** Randevu oluşturma, boş saat hesabı, onay/red/tamamlama ve aşı takvimi `Services/` klasöründeki servislerde yazılıdır. MVC sayfaları, REST API ve MCP araçları bu servisleri çağırır. Örneğin çakışan bir randevu hangi yoldan denenirse denensin aynı kontrolden geçer ve aynı hata mesajını alır.

### Randevu Kontrolleri (`RandevuServisi.RandevuOlustur`)

1. Tarih geçmişte olamaz, en fazla 60 gün ileri olabilir.
2. Evcil hayvan randevuyu alan üyeye ait olmalıdır.
3. Seçilen veteriner seçilen hizmeti veriyor olmalıdır.
4. Randevu (başlangıç + hizmet süresi) veterinerin o günkü çalışma saatine tamamen sığmalıdır.
5. Veterinerin aktif (Bekliyor/Onaylandı) başka bir randevusuyla çakışmamalıdır.
6. Aynı hayvanın o saatte başka randevusu olmamalıdır.

İki zaman aralığının çakışması: `baslangic1 < bitis2 && baslangic2 < bitis1`. Örneğin 10:00–12:00 ile 12:00–12:30 çakışmaz.

### Yetkilendirme

- `[Authorize(Roles = ...)]` ile her controller'a sadece ilgili roller girebilir.
- Üye, adres çubuğunda id değiştirerek başka bir üyenin hayvanını, aşı kaydını veya randevusunu göremez. Bütün sorgular giriş yapan kullanıcının id'siyle filtrelenir; başkasına ait kayıt istenirse 404 döner.
- Veteriner sadece kendisine alınmış randevuları görebilir ve değiştirebilir.
- Formlarda `[ValidateAntiForgeryToken]` ile CSRF koruması vardır.
- Doğrulama hem sunucu tarafında (Data Annotations + `ModelState`) hem istemci tarafında (jQuery Validation) yapılır.

## 6. Ekran Görüntüleri

**Ana sayfa:** Örnek randevu kartı ve hizmet/ücret panosu.
![Ana sayfa](docs/ekran-goruntuleri/ana-sayfa.jpg)

**Çakışma uyarısı:** Burakcan Özdağ'ın 10:00–12:00 arası 120 dakikalık bir kısırlaştırma randevusu varken admin, 12:00'deki muayeneyi 11:00'e taşımaya çalışıyor. Düzenleme de randevu alırken kullanılan kontrollerden geçtiği için sistem nedenini açıklayıp kaydetmiyor.
![Çakışma uyarısı](docs/ekran-goruntuleri/cakisma-uyarisi.jpg)

**Hayvan detayı ve aşı kayıtları:** Sonraki dozu 30 gün içinde olan aşı "Yaklaşıyor", tarihi geçmiş olan "Gecikti" olarak işaretleniyor.
![Aşı kayıtları](docs/ekran-goruntuleri/asi-kayitlari.jpg)

**Veteriner randevu paneli:** Burakcan Özdağ sadece kendisine alınan randevuları görüyor; onaylıyor, reddediyor ve muayene notu giriyor.
![Veteriner paneli](docs/ekran-goruntuleri/veteriner-paneli.jpg)

**Admin paneli:** Kartlardan klinik, hizmet, veteriner, kullanıcı, evcil hayvan ve randevu yönetimine geçiliyor.
![Admin paneli](docs/ekran-goruntuleri/admin-paneli.jpg)

## 7. REST API

Bütün uçlar entity yerine DTO döndürür. Giriş gerektiren uçlarda giriş yoksa **401**, yetki yoksa **403** döner (giriş sayfasına yönlendirme yapılmaz).

| Metot | Uç | Açıklama | Yetki |
|---|---|---|---|
| GET | `/api/veterinerler?uzmanlik=&hizmetId=&klinikId=` | Veterinerleri listeler, LINQ ile filtreler | Herkes |
| GET | `/api/veterinerler/{id}` | Tek veteriner (yoksa 404) | Herkes |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15` | Seçilen tarihte, seçilen hizmet için boş saati olan hekimler | Herkes |
| GET | `/api/hizmetler?klinikId=&enFazlaSure=` | Hizmetler | Herkes |
| GET | `/api/hizmetler/{id}` | Tek hizmet | Herkes |
| POST | `/api/hizmetler` | Hizmet ekler (**201** + Location) | Admin |
| PUT | `/api/hizmetler/{id}` | Hizmet günceller (**204**) | Admin |
| DELETE | `/api/hizmetler/{id}` | Hizmet siler (**204**, randevusu varsa **409**) | Admin |
| GET | `/api/hayvanlar` | Kullanıcının evcil hayvanları | Giriş yapmış |
| GET | `/api/hayvanlar/{id}/asilar` | Aşı geçmişi, yaklaşan ve geciken aşılar | Giriş yapmış (sadece kendi hayvanı) |
| GET | `/api/randevular?durum=Bekliyor` | Kullanıcının randevuları | Üye |
| POST | `/api/randevular` | Randevu oluşturur (**201**, uygun değilse **400** + neden) | Üye |
| GET | `/api/raporlar/hizmet-ciro?baslangic=&bitis=` | Hizmet türüne göre randevu sayısı ve ciro | Admin |

### Örnek İstek / Cevap

**İstek:**
```http
GET /api/veterinerler/1
```

**Cevap (200 OK):**
```json
{
  "id": 1,
  "adSoyad": "Mehmet Okyay",
  "uzmanlikAlanlari": ["Küçük hayvan", "Dermatoloji"],
  "klinikAdi": "VetKlinik Serdivan",
  "hizmetler": ["Aşı", "Genel Muayene", "Tıraş ve Bakım"]
}
```

**Olmayan kayıt (404 Not Found):**
```http
GET /api/veterinerler/999
```
```json
{ "mesaj": "Veteriner bulunamadı." }
```

**Uygun hekimler (LINQ + servis):**
```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15
```
```json
[
  { "veterinerId": 1, "adSoyad": "Mehmet Okyay", "uzmanlikAlani": "Küçük hayvan, Dermatoloji",
    "bosSaatler": ["09:00", "09:15", "09:30", "..."] },
  { "veterinerId": 2, "adSoyad": "Burakcan Özdağ", "uzmanlikAlani": "Cerrahi, Küçük hayvan",
    "bosSaatler": ["10:00", "10:15", "..."] },
  { "veterinerId": 3, "adSoyad": "Ensar Yeşil", "uzmanlikAlani": "Egzotik hayvan",
    "bosSaatler": ["09:00", "09:15", "..."] }
]
```

Diğer örnek istekler `VetKlinik/VetKlinik.http` dosyasındadır.

## 8. MCP Sunucusu

Uygulama `http://localhost:5080/mcp` adresinde bir MCP sunucusu (Streamable HTTP) içerir. Resmî **ModelContextProtocol.AspNetCore** paketi kullanılmıştır.

### Araçlar

| Araç | Parametreler | Ne yapar | Veri yazar mı? |
|---|---|---|---|
| `uygun_saatler` | `hizmetId`, `tarih` (yyyy-MM-dd) | O gün boş olan hekim ve saatleri listeler | Hayır |
| `asi_takvimi` | `hayvanAdi` | Hayvanın yapılan, yaklaşan ve geciken aşılarını döner | Hayır |
| `randevu_olustur` | `evcilHayvanId`, `hizmetId`, `veterinerId`, `tarih`, `saat` (HH:mm) | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar | **Evet** |
| `hizmetler` | - | Hizmetleri id'leriyle listeler | Hayır |
| `hayvanlarim` | - | Kullanıcının hayvanlarını id'leriyle listeler | Hayır |

Araçlar kendi iş kuralı içermez; MVC sayfaları ve REST API ile aynı `RandevuServisi` ve `AsiServisi` metotlarını çağırır.

### Yetkilendirme

- MCP istemcileri tarayıcı çerezi kullanamadığı için her kullanıcı **MCP Anahtarım** sayfasından kendine bir anahtar oluşturur. İstemci bu anahtarı `Authorization: Bearer vk_...` başlığıyla gönderir.
- Veritabanında anahtarın kendisi değil, **SHA-256 özeti** tutulur. Anahtar sadece oluşturulduğu anda bir kez gösterilir.
- `/mcp` ucu `RequireAuthorization` ile korunur; anahtarsız veya geçersiz anahtarlı istek **401** alır.
- Araçlar giriş yapan kullanıcıyı SDK'nın sağladığı `ClaimsPrincipal` parametresiyle alır. Bu parametre aracın giriş şemasında yer almaz, yani asistan başka bir kullanıcının adına işlem yapamaz. `asi_takvimi` ve `hayvanlarim` sadece kullanıcının kendi hayvanlarını döndürür. `randevu_olustur` sadece kendi hayvanı için ve sadece üye hesabıyla çalışır.

### Bağlanma

**MCP Inspector:**
```bash
npx @modelcontextprotocol/inspector
```
Transport: *Streamable HTTP*, URL: `http://localhost:5080/mcp`, Header: `Authorization: Bearer vk_...`

**VS Code** (`.vscode/mcp.json`):
```json
{
  "servers": {
    "vetklinik": {
      "type": "http",
      "url": "http://localhost:5080/mcp",
      "headers": { "Authorization": "Bearer vk_ANAHTARINIZ" }
    }
  }
}
```

### Örnek Araç Çağrıları

**`asi_takvimi`** ("Pamuk'un bir sonraki aşısı ne zaman?"):
```json
// istek
{ "name": "asi_takvimi", "arguments": { "hayvanAdi": "pamuk" } }

// cevap
[
  {
    "hayvan": "Pamuk",
    "siradakiAsi": { "asi": "Kuduz", "tarih": "2026-12-20" },
    "yaklasanAsilar": [ { "asi": "Kuduz", "tarih": "2026-12-20" } ],
    "gecikenAsilar": [ { "asi": "Karma (FVRCP)", "tarih": "2026-11-01" } ],
    "yapilanAsilar": [
      { "asi": "Kuduz", "tarih": "2025-12-20" },
      { "asi": "Karma (FVRCP)", "tarih": "2025-11-01" }
    ]
  }
]
```

**`randevu_olustur`**: Uygun olmadığında nedenini açıklıyor. Bu mesajlar MVC sayfasındakiyle birebir aynı, çünkü aynı servisten geliyor:

| İstek | Cevap |
|---|---|
| Tıraş ve Bakım (45 dk), Mehmet Okyay, 16:30 | Randevu oluşturulamadı: Mehmet Okyay o gün 09:00-17:00 saatleri arasında çalışıyor. Tıraş ve Bakım 45 dakika sürdüğü için 16:30 - 17:15 aralığı çalışma saatine sığmıyor. |
| Genel Muayene, Burakcan Özdağ, 11:00 | Randevu oluşturulamadı: Burakcan Özdağ 10:00 - 12:00 arasında başka bir randevuda. Seçtiğiniz 11:00 - 11:30 aralığı bununla çakışıyor. |
| Kısırlaştırma, Mehmet Okyay | Randevu oluşturulamadı: Mehmet Okyay 'Kısırlaştırma' hizmetini vermiyor. |
| Aşı, Mehmet Okyay, 16.12.2026 10:00 | Randevu talebi oluşturuldu (no: 6). Tarih: 16.12.2026 10:00 - 10:15, ücret: 500,00 TL. Durum: Bekliyor. |

### MCP İstemcisinden Çağrı

MCP Inspector ile `asi_takvimi` aracı `pamuk` parametresiyle çağrıldı. Cevap uygulamanın kendi veritabanından geliyor; sıradaki aşı Kuduz (20.12.2026), geciken aşı Karma (FVRCP).

![MCP Inspector](docs/ekran-goruntuleri/mcp-inspector.png)
