using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

public static class VeriBaslatici
{
    public static async Task BaslatAsync(IServiceProvider hizmetSaglayici)
    {
        using var kapsam = hizmetSaglayici.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        var rolYoneticisi = kapsam.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = kapsam.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        await db.Database.MigrateAsync();

        string[] roller = { "Admin", "Veteriner", "Uye" };
        foreach (var rol in roller)
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
            {
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
            }
        }

        // 1. Admin hesabı
        var adminEposta = "b241210036@sakarya.edu.tr";
        var admin = await kullaniciYoneticisi.FindByEmailAsync(adminEposta);
        if (admin == null)
        {
            admin = new AppUser
            {
                UserName = adminEposta,
                Email = adminEposta,
                AdSoyad = "Sistem Yöneticisi",
                EmailConfirmed = true
            };
            var sonuc = await kullaniciYoneticisi.CreateAsync(admin, "sau");
            if (sonuc.Succeeded)
            {
                await kullaniciYoneticisi.AddToRoleAsync(admin, "Admin");
            }
        }

        // 2. Örnek Veteriner hesapları
        var vet1 = await KullaniciOlusturVeyaGetirAsync(
            kullaniciYoneticisi, "vet.ayse@patiklinik.com", "vet123", "Dr. Ayşe Yılmaz", "Veteriner");
        var vet2 = await KullaniciOlusturVeyaGetirAsync(
            kullaniciYoneticisi, "vet.mehmet@patiklinik.com", "vet123", "Dr. Mehmet Kaya", "Veteriner");

        // 3. Örnek Üye hesabı
        var uye = await KullaniciOlusturVeyaGetirAsync(
            kullaniciYoneticisi, "uye@patiklinik.com", "uye123", "Ali Demir", "Uye");

        // 4. Örnek Klinik
        if (!await db.Klinikler.AnyAsync())
        {
            var klinik = new Klinik
            {
                Ad = "Sakarya Pati Veteriner Kliniği",
                Adres = "Serdivan, İstiklal Mah. Bağlar Cad. No:42, Sakarya",
                Telefon = "0264 211 54 54",
                AcilisSaati = new TimeSpan(8, 30, 0),
                KapanisSaati = new TimeSpan(19, 0, 0)
            };
            db.Klinikler.Add(klinik);
            await db.SaveChangesAsync();

            var hizmetler = new List<Hizmet>
            {
                new() { Ad = "Muayene", Aciklama = "Genel fiziksel muayene, ateş ve vital bulgu kontrolü.", SureDakika = 30, Ucret = 600, KlinikId = klinik.Id },
                new() { Ad = "Aşı Uygulaması", Aciklama = "Kuduz, karma, lösemi ve iç-dış parazit aşı uygulamaları.", SureDakika = 20, Ucret = 450, KlinikId = klinik.Id },
                new() { Ad = "Kısırlaştırma", Aciklama = "Anestezi ve operasyon sonrası kontrol dahil kısırlaştırma işlemi.", SureDakika = 90, Ucret = 3500, KlinikId = klinik.Id },
                new() { Ad = "Diş Temizliği", Aciklama = "Ultrasonik diş taşı temizliği ve ağız sağlığı bakımı.", SureDakika = 45, Ucret = 1500, KlinikId = klinik.Id },
                new() { Ad = "Tıraş ve Bakım", Aciklama = "Hijyenik tıraş, tırnak kesimi ve kulak temizliği.", SureDakika = 60, Ucret = 900, KlinikId = klinik.Id }
            };
            db.Hizmetler.AddRange(hizmetler);
            await db.SaveChangesAsync();

            var veteriner1 = new Veteriner
            {
                AdSoyad = "Dr. Ayşe Yılmaz",
                UzmanlikAlani = "Dahiliye ve Koruyucu Hekimlik",
                MusaitlikGunleri = "Pazartesi,Sali,Carsamba,Persembe,Cuma",
                BaslangicSaati = new TimeSpan(9, 0, 0),
                BitisSaati = new TimeSpan(17, 30, 0),
                AppUserId = vet1.Id
            };

            var veteriner2 = new Veteriner
            {
                AdSoyad = "Dr. Mehmet Kaya",
                UzmanlikAlani = "Cerrahi ve Diş Sağlığı",
                MusaitlikGunleri = "Pazartesi,Sali,Carsamba,Persembe,Cuma,Cumartesi",
                BaslangicSaati = new TimeSpan(10, 0, 0),
                BitisSaati = new TimeSpan(18, 30, 0),
                AppUserId = vet2.Id
            };

            db.Veterinerler.AddRange(veteriner1, veteriner2);
            await db.SaveChangesAsync();

            // Veteriner - Hizmet ilişkileri
            db.VeterinerHizmetler.AddRange(
                new VeterinerHizmet { VeterinerId = veteriner1.Id, HizmetId = hizmetler[0].Id }, // Muayene
                new VeterinerHizmet { VeterinerId = veteriner1.Id, HizmetId = hizmetler[1].Id }, // Aşı
                new VeterinerHizmet { VeterinerId = veteriner1.Id, HizmetId = hizmetler[4].Id }, // Tıraş ve Bakım
                new VeterinerHizmet { VeterinerId = veteriner2.Id, HizmetId = hizmetler[0].Id }, // Muayene
                new VeterinerHizmet { VeterinerId = veteriner2.Id, HizmetId = hizmetler[1].Id }, // Aşı
                new VeterinerHizmet { VeterinerId = veteriner2.Id, HizmetId = hizmetler[2].Id }, // Kısırlaştırma
                new VeterinerHizmet { VeterinerId = veteriner2.Id, HizmetId = hizmetler[3].Id }  // Diş Temizliği
            );
            await db.SaveChangesAsync();

            // Örnek üyenin evcil hayvanları ve aşı kayıtları
            var pamuk = new EvcilHayvan
            {
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "British Shorthair",
                DogumTarihi = DateTime.Today.AddYears(-2).AddMonths(-3),
                Kilo = 4.2,
                AppUserId = uye.Id
            };

            var karabas = new EvcilHayvan
            {
                Ad = "Karabaş",
                Tur = "Köpek",
                Irk = "Golden Retriever",
                DogumTarihi = DateTime.Today.AddYears(-3).AddMonths(-1),
                Kilo = 28.5,
                AppUserId = uye.Id
            };

            db.EvcilHayvanlar.AddRange(pamuk, karabas);
            await db.SaveChangesAsync();

            db.AsiKayitlari.AddRange(
                new AsiKaydi
                {
                    EvcilHayvanId = pamuk.Id,
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = DateTime.Today.AddMonths(-11),
                    SonrakiDozTarihi = DateTime.Today.AddDays(12),
                    Not = "Yıllık tekrar dozu yaklaşıyor."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = pamuk.Id,
                    AsiAdi = "Karma Aşı",
                    YapildigiTarih = DateTime.Today.AddMonths(-6),
                    SonrakiDozTarihi = DateTime.Today.AddMonths(6),
                    Not = "Yan etki gözlenmedi."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = karabas.Id,
                    AsiAdi = "İç-Dış Parazit",
                    YapildigiTarih = DateTime.Today.AddMonths(-2),
                    SonrakiDozTarihi = DateTime.Today.AddDays(5),
                    Not = "3 ayda bir tekrarlanmalı."
                }
            );

            // Örnek gelecek randevu (bir sonraki iş günü saat 11:00)
            var randevuGunu = DateTime.Today.AddDays(1);
            while (randevuGunu.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                randevuGunu = randevuGunu.AddDays(1);
            }

            var baslangic = randevuGunu.AddHours(11);
            db.Randevular.Add(new Randevu
            {
                EvcilHayvanId = pamuk.Id,
                HizmetId = hizmetler[0].Id,
                VeterinerId = veteriner1.Id,
                BaslangicTarihSaati = baslangic,
                BitisTarihSaati = baslangic.AddMinutes(hizmetler[0].SureDakika),
                Ucret = hizmetler[0].Ucret,
                Durum = RandevuDurumu.Onaylandi,
                MuayeneNotu = null
            });

            // Örnek tamamlanmış geçmiş randevu (ciro raporunda görünmesi için)
            var gecmisGun = DateTime.Today.AddDays(-5).AddHours(14);
            db.Randevular.Add(new Randevu
            {
                EvcilHayvanId = karabas.Id,
                HizmetId = hizmetler[3].Id,
                VeterinerId = veteriner2.Id,
                BaslangicTarihSaati = gecmisGun,
                BitisTarihSaati = gecmisGun.AddMinutes(hizmetler[3].SureDakika),
                Ucret = hizmetler[3].Ucret,
                Durum = RandevuDurumu.Tamamlandi,
                MuayeneNotu = "Diş taşları temizlendi, diş eti sağlığı iyi durumda."
            });

            await db.SaveChangesAsync();
        }
    }

    private static async Task<AppUser> KullaniciOlusturVeyaGetirAsync(
        UserManager<AppUser> kullaniciYoneticisi,
        string eposta,
        string sifre,
        string adSoyad,
        string rol)
    {
        var kullanici = await kullaniciYoneticisi.FindByEmailAsync(eposta);
        if (kullanici == null)
        {
            kullanici = new AppUser
            {
                UserName = eposta,
                Email = eposta,
                AdSoyad = adSoyad,
                EmailConfirmed = true
            };
            var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, sifre);
            if (sonuc.Succeeded)
            {
                await kullaniciYoneticisi.AddToRoleAsync(kullanici, rol);
            }
        }
        return kullanici;
    }
}
