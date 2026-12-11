# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Öğrenci ve Ders Bilgileri

| Alan | Bilgi |
| :--- | :--- |
| **Proje Adı** | Veteriner Kliniği Randevu ve Hasta Takip Sistemi |
| **Öğrenci No** | `b241210036` |
| **Ad Soyad** | Muhammed Furkan Aslan |
| **Ders Grubu** | `1A Grubu` |
| **GitHub Bağlantısı** | https://github.com/FurkanAslan2005/VeterinerKlinigi |
| **Teknoloji Yığını** | ASP.NET Core MVC (.NET 10), Entity Framework Core (SQLite), ASP.NET Core Identity, Bootstrap 5, REST API, Model Context Protocol (`ModelContextProtocol.AspNetCore`) |

---

## Proje Tanıtımı

**Veteriner Kliniği Randevu ve Hasta Takip Sistemi**, veteriner kliniklerinin hizmetlerini, hekim çalışma programlarını, hasta (evcil hayvan) kayıtlarını, aşı takvimlerini ve randevu süreçlerini tek bir web uygulaması üzerinden yönetmesini sağlayan bir sistemdir.

### Temel Özellikler
- **Rol Tabanlı Yetkilendirme (ASP.NET Core Identity):** `Admin`, `Veteriner` ve `Uye` rolleri.
- **Ortak Servis Katmanı (`Services/`):** MVC Controller'lar, REST API uçları ve MCP araçları aynı iş kurallarını (`KlinikServisi`, `VeterinerServisi`, `EvcilHayvanServisi`, `RandevuServisi`) kullanır.
- **Akıllı Randevu Çakışma ve Müsaitlik Kontrolü:** Seçilen tarih/saatin veterinerin çalışma günleri ve saatleri ile klinik çalışma saatleri içinde olup olmadığı ve hizmet süresi dahil aktif (`Bekliyor`/`Onaylandi`) randevularla çakışma olup olmadığı denetlenir.
- **Aşı Takibi, Hatırlatmalar ve Aşı Karnesi:** Hayvan sahipleri evcil hayvanlarına ait aşıları kaydedebilir, yaklaşan veya gecikmiş dozları ana sayfada ve aşı takviminde belirgin uyarılarla görebilir ve IDOR korumalı yazdırılabilir **Aşı Karnesi** çıktısı alabilir.
- **Arama, Filtreleme ve Yönetim Özeti (Dashboard):** Hizmetler, veterinerler ve randevular sayfalarında çoklu filtreleme ile Admin rolüne özel özet istatistik, son randevular ve gelir takip ekranı bulunur.
- **IDOR ve Over-Posting Koruması:** `Uye` rolündeki kullanıcılar yalnızca kendi evcil hayvanlarına, aşılarına ve randevularına erişebilir; tüm POST işlemlerinde `ViewModel` ve `[ValidateAntiForgeryToken]` kullanılır.
- **REST API ve MCP Sunucusu:** Dış istemciler ve yapay zekâ asistanları için DTO tabanlı REST API uçları ile yetkilendirme korumalı MCP (`/mcp`) araçları sunulur.

---

## Veritabanı ER Diyagramı

```mermaid
erDiagram
    AppUser ||--o{ EvcilHayvan : "sahiptir"
    AppUser ||--o| Veteriner : "hesap_baglantisi"
    Klinik ||--o{ Hizmet : "sunar"
    Veteriner ||--o{ VeterinerHizmet : "verir"
    Hizmet ||--o{ VeterinerHizmet : "atanir"
    EvcilHayvan ||--o{ AsiKaydi : "asi_gecmisi"
    EvcilHayvan ||--o{ Randevu : "alir"
    Hizmet ||--o{ Randevu : "icerir"
    Veteriner ||--o{ Randevu : "bakar"

    AppUser {
        string Id PK
        string AdSoyad
        string Email
    }

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeSpan AcilisSaati
        TimeSpan KapanisSaati
    }

    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }

    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string MusaitlikGunleri
        TimeSpan BaslangicSaati
        TimeSpan BitisSaati
        string AppUserId FK
    }

    VeterinerHizmet {
        int VeterinerId PK, FK
        int HizmetId PK, FK
    }

    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        DateTime DogumTarihi
        double Kilo
        string FotografYolu
        string AppUserId FK
    }

    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateTime YapildigiTarih
        DateTime SonrakiDozTarihi
        string Not
    }

    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        DateTime BaslangicTarihSaati
        DateTime BitisTarihSaati
        decimal Ucret
        int Durum
        string MuayeneNotu
        DateTime OlusturulmaTarihi
    }
```

---

## Örnek Hesap Bilgileri (Seed Data)

Uygulama ilk kez çalıştırıldığında aşağıdaki roller, hesaplar, örnek klinik, hizmetler, evcil hayvanlar ve aşı kayıtları otomatik olarak oluşturulur:

| Rol | Ad Soyad | E-posta | Şifre |
| :--- | :--- | :--- | :--- |
| **Admin** | Sistem Yöneticisi | `b241210036@sakarya.edu.tr` | `sau` |
| **Veteriner** | Dr. Ayşe Yılmaz | `vet.ayse@patiklinik.com` | `vet123` |
| **Veteriner** | Dr. Mehmet Kaya | `vet.mehmet@patiklinik.com` | `vet123` |
| **Üye (Hayvan Sahibi)** | Ali Demir | `uye@patiklinik.com` | `uye123` |

---

## REST API Uçları

Tüm REST API uçları ortak servis katmanını kullanır, doğrudan veritabanı varlığı yerine **DTO** döndürür ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`) üretir.

### 1. Veterinerleri Filtreli Listeleme
- **İstek:** `GET /api/veterinerler?uzmanlik=Cerrahi&hizmetId=1&gun=Pazartesi&arama=Mehmet`
- **Durum Kodu:** `200 OK`
- **Örnek Cevap (JSON):**
```json
[
  {
    "id": 2,
    "adSoyad": "Dr. Mehmet Kaya",
    "uzmanlikAlani": "Cerrahi ve Diş Sağlığı",
    "musaitlikGunleri": "Pazartesi, Salı, Çarşamba, Perşembe, Cuma, Cumartesi",
    "baslangicSaati": "10:00",
    "bitisSaati": "18:30",
    "hizmetler": [
      "Aşı Uygulaması",
      "Diş Temizliği",
      "Kısırlaştırma",
      "Muayene"
    ]
  }
]
```

### 2. Tarih ve Hizmete Göre Uygun Hekim / Saatleri Getirme
- **İstek:** `GET /api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-07`
- **Durum Kodları:** `200 OK`, `400 Bad Request`, `404 Not Found`
- **Örnek Cevap (JSON):**
```json
[
  {
    "hizmetId": 1,
    "hizmetAdi": "Muayene",
    "sureDakika": 30,
    "ucret": 600,
    "tarih": "2026-12-07",
    "veterinerId": 1,
    "veterinerAdSoyad": "Dr. Ayşe Yılmaz",
    "uzmanlikAlani": "Dahiliye ve Koruyucu Hekimlik",
    "uygunSaatler": ["09:00", "09:30", "10:00", "10:30", "11:00"]
  }
]
```

### 3. Yeni Randevu Oluşturma (`[Authorize(Roles = "Uye,Admin")]`)
- **İstek:** `POST /api/randevular`
```json
{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangicTarihSaati": "2026-12-07T10:00:00"
}
```
- **Durum Kodları:** `201 Created`, `400 Bad Request`, `401 Unauthorized`
- **Örnek Cevap (`201 Created`):**
```json
{
  "id": 3,
  "evcilHayvanId": 1,
  "evcilHayvanAdi": "Pamuk",
  "hizmetId": 1,
  "hizmetAdi": "Muayene",
  "veterinerId": 1,
  "veterinerAdSoyad": "Dr. Ayşe Yılmaz",
  "baslangicTarihSaati": "2026-12-07T10:00:00",
  "bitisTarihSaati": "2026-12-07T10:30:00",
  "ucret": 600,
  "durum": "Bekliyor",
  "muayeneNotu": null
}
```

### 4. Evcil Hayvanın Geçmiş ve Yaklaşan Aşılarını Getirme (`[Authorize]`, IDOR Korumalı)
- **İstek:** `GET /api/asilar/evcil-hayvan/1`
- **Durum Kodları:** `200 OK`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`
- **Örnek Cevap (JSON):**
```json
{
  "evcilHayvanId": 1,
  "hayvanAdi": "Pamuk",
  "tur": "Kedi",
  "irk": "British Shorthair",
  "gecmisAsilar": [
    {
      "id": 2,
      "asiAdi": "Karma Aşı",
      "yapildigiTarih": "2026-05-30T00:00:00",
      "sonrakiDozTarihi": "2027-05-30T00:00:00",
      "not": "Yan etki gözlenmedi.",
      "kalanGun": 181
    }
  ],
  "yaklasanAsilar": [
    {
      "id": 1,
      "asiAdi": "Kuduz Aşısı",
      "yapildigiTarih": "2025-12-30T00:00:00",
      "sonrakiDozTarihi": "2026-12-12T00:00:00",
      "not": "Yıllık tekrar dozu yaklaşıyor.",
      "kalanGun": 12
    }
  ]
}
```

### 5. Hizmet Türüne Göre Randevu Sayısı ve Ciro Raporu (`[Authorize(Roles = "Admin")]`)
- **İstek:** `GET /api/randevular/ciro-raporu?baslangic=2026-01-01&bitis=2026-12-31`
- **Durum Kodları:** `200 OK`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`
- **Örnek Cevap (JSON):**
```json
[
  {
    "hizmetId": 4,
    "hizmetAdi": "Diş Temizliği",
    "toplamRandevuSayisi": 1,
    "bekleyenSayisi": 0,
    "onaylananSayisi": 0,
    "tamamlananSayisi": 1,
    "reddedilenSayisi": 0,
    "aktifVeTamamlananCiro": 1500,
    "tamamlananCiro": 1500
  }
]
```

---

## MCP (Model Context Protocol) Sunucusu

Uygulama, resmi `ModelContextProtocol.AspNetCore` paketi ile **Streamable HTTP** tabanlı bir MCP sunucusu barındırır:

- **Endpoint:** `/mcp`
- **Yetkilendirme:** `MapMcp("/mcp").RequireAuthorization()` ve `AddAuthorizationFilters()` ile korunur. Giriş yapmamış istemciler `401 Unauthorized` alır; giriş yapmış kullanıcılar yalnızca kendi evcil hayvan ve randevu verilerine erişebilir (`IHttpContextAccessor` + servis katmanı sahiplik kontrolü).

### Tanımlı MCP Araçları (`Mcp/VeterinerMcpAraclari.cs`)

| Araç Adı | Parametreler | Açıklama |
| :--- | :--- | :--- |
| `uygun_saatler` | `int hizmetId, DateTime tarih` | Seçilen hizmet ve tarih için uygun veteriner hekimleri ve boş saat dilimlerini JSON olarak döndürür. |
| `asi_takvimi` | `string hayvanAdi` | Giriş yapmış kullanıcının belirttiği evcil hayvanına ait geçmiş ve yaklaşan aşı kayıtlarını döndürür. |
| `randevu_olustur` | `int evcilHayvanId, int hizmetId, int veterinerId, DateTime tarihSaat` | Sahiplik, müsaitlik ve çakışma kurallarını `RandevuServisi` üzerinden doğrulayarak yeni randevu oluşturur. |

### Örnek MCP Araç Çağrısı (`tools/call`)
```json
{
  "jsonrpc": "2.0",
  "id": 1,
  "method": "tools/call",
  "params": {
    "name": "asi_takvimi",
    "arguments": {
      "hayvanAdi": "Pamuk"
    }
  }
}
```

---

## Kurulum ve Çalıştırma

```bash
# 1. Paketleri geri yükle
dotnet restore

# 2. Veritabanı migration oluştur ve uygula
dotnet ef migrations add InitialCreate
dotnet ef database update

# 3. Uygulamayı derle ve çalıştır
dotnet build
dotnet run
```
