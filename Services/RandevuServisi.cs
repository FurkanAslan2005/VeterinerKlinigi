using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Services;

public class RandevuServisi
{
    private readonly UygulamaDbContext _db;

    public RandevuServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IslemSonucu<List<UygunSaatlerDto>>> UygunSaatleriGetirAsync(
        int hizmetId,
        DateTime tarih,
        int? veterinerId = null)
    {
        var hizmet = await _db.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null)
            return IslemSonucu<List<UygunSaatlerDto>>.Hata("Seçilen hizmet bulunamadı.");

        var hedefGun = tarih.Date;
        if (hedefGun < DateTime.Today)
            return IslemSonucu<List<UygunSaatlerDto>>.Hata("Geçmiş bir tarih için uygun saat sorgulanamaz.");

        var veterinerSorgu = _db.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId));

        if (veterinerId.HasValue)
        {
            veterinerSorgu = veterinerSorgu.Where(v => v.Id == veterinerId.Value);
        }

        var veterinerler = await veterinerSorgu.OrderBy(v => v.AdSoyad).ToListAsync();
        var gunSonu = hedefGun.AddDays(1);

        var aktifRandevular = await _db.Randevular
            .Where(r =>
                r.BaslangicTarihSaati >= hedefGun &&
                r.BaslangicTarihSaati < gunSonu &&
                (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .ToListAsync();

        var sonuclar = new List<UygunSaatlerDto>();
        var simdi = DateTime.Now;

        foreach (var vet in veterinerler)
        {
            if (!GunYardimcisi.GunMusaitMi(vet.MusaitlikGunleri, hedefGun.DayOfWeek))
                continue;

            var calismaBaslangic = vet.BaslangicSaati;
            var calismaBitis = vet.BitisSaati;

            if (hizmet.Klinik != null)
            {
                if (hizmet.Klinik.AcilisSaati > calismaBaslangic)
                    calismaBaslangic = hizmet.Klinik.AcilisSaati;
                if (hizmet.Klinik.KapanisSaati < calismaBitis)
                    calismaBitis = hizmet.Klinik.KapanisSaati;
            }

            var vetRandevulari = aktifRandevular
                .Where(r => r.VeterinerId == vet.Id)
                .ToList();

            var uygunSlotlar = new List<string>();
            var slot = hedefGun.Add(calismaBaslangic);
            var mesaiSonu = hedefGun.Add(calismaBitis);

            while (slot.AddMinutes(hizmet.SureDakika) <= mesaiSonu)
            {
                var slotBitis = slot.AddMinutes(hizmet.SureDakika);
                var gecmisMi = slot <= simdi;
                var cakismaVarMi = vetRandevulari.Any(r =>
                    r.BaslangicTarihSaati < slotBitis && r.BitisTarihSaati > slot);

                if (!gecmisMi && !cakismaVarMi)
                {
                    uygunSlotlar.Add(slot.ToString("HH:mm"));
                }

                slot = slot.AddMinutes(30);
            }

            if (uygunSlotlar.Any())
            {
                sonuclar.Add(new UygunSaatlerDto
                {
                    HizmetId = hizmet.Id,
                    HizmetAdi = hizmet.Ad,
                    SureDakika = hizmet.SureDakika,
                    Ucret = hizmet.Ucret,
                    Tarih = hedefGun.ToString("yyyy-MM-dd"),
                    VeterinerId = vet.Id,
                    VeterinerAdSoyad = vet.AdSoyad,
                    UzmanlikAlani = vet.UzmanlikAlani,
                    UygunSaatler = uygunSlotlar
                });
            }
        }

        return IslemSonucu<List<UygunSaatlerDto>>.Tamam(
            sonuclar,
            sonuclar.Any()
                ? "Uygun veteriner ve saatler listelendi."
                : "Seçilen tarih ve hizmet için uygun randevu saati bulunamadı.");
    }

    public async Task<IslemSonucu<Randevu>> RandevuOlusturAsync(
        int evcilHayvanId,
        int hizmetId,
        int veterinerId,
        DateTime baslangicTarihSaati,
        string kullaniciId,
        bool adminMi = false)
    {
        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == evcilHayvanId);
        if (hayvan == null)
            return IslemSonucu<Randevu>.Hata("Seçilen evcil hayvan bulunamadı.");

        if (!adminMi && !string.Equals(hayvan.AppUserId, kullaniciId, StringComparison.Ordinal))
            return IslemSonucu<Randevu>.Hata("Sadece kendi evcil hayvanınız için randevu oluşturabilirsiniz.");

        var hizmet = await _db.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null)
            return IslemSonucu<Randevu>.Hata("Seçilen hizmet bulunamadı.");

        var veteriner = await _db.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null)
            return IslemSonucu<Randevu>.Hata("Seçilen veteriner hekim bulunamadı.");

        if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            return IslemSonucu<Randevu>.Hata($"{veteriner.AdSoyad} seçilen '{hizmet.Ad}' hizmetini vermemektedir.");

        if (baslangicTarihSaati <= DateTime.Now)
            return IslemSonucu<Randevu>.Hata("Geçmiş bir tarih veya saat için randevu oluşturulamaz.");

        var bitisTarihSaati = baslangicTarihSaati.AddMinutes(hizmet.SureDakika);
        if (bitisTarihSaati.Date != baslangicTarihSaati.Date)
            return IslemSonucu<Randevu>.Hata("Randevu süresi çalışma günü dışına taşmaktadır.");

        // 1. Hekimin müsaitlik gün kontrolü
        if (!GunYardimcisi.GunMusaitMi(veteriner.MusaitlikGunleri, baslangicTarihSaati.DayOfWeek))
        {
            var gunAdi = GunYardimcisi.GunEtiketiGetir(baslangicTarihSaati.DayOfWeek);
            return IslemSonucu<Randevu>.Hata(
                $"{veteriner.AdSoyad}, {gunAdi} günleri çalışmamaktadır. Müsait günler: {GunYardimcisi.GunleriFormatla(veteriner.MusaitlikGunleri)}.");
        }

        // 2. Hekimin çalışma saat aralığı kontrolü
        var basSaat = baslangicTarihSaati.TimeOfDay;
        var bitSaat = bitisTarihSaati.TimeOfDay;

        if (basSaat < veteriner.BaslangicSaati || bitSaat > veteriner.BitisSaati)
        {
            return IslemSonucu<Randevu>.Hata(
                $"Seçilen saat aralığı ({baslangicTarihSaati:HH:mm} - {bitisTarihSaati:HH:mm}), {veteriner.AdSoyad} çalışma saatleri ({veteriner.BaslangicSaati:hh\\:mm} - {veteriner.BitisSaati:hh\\:mm}) dışındadır.");
        }

        // 3. Klinik çalışma saat aralığı kontrolü
        if (hizmet.Klinik != null && (basSaat < hizmet.Klinik.AcilisSaati || bitSaat > hizmet.Klinik.KapanisSaati))
        {
            return IslemSonucu<Randevu>.Hata(
                $"Seçilen saat aralığı klinik çalışma saatleri ({hizmet.Klinik.AcilisSaati:hh\\:mm} - {hizmet.Klinik.KapanisSaati:hh\\:mm}) dışındadır.");
        }

        // 4. Hekimin Bekliyor / Onaylandi randevularıyla çakışma kontrolü
        var cakisanRandevu = await _db.Randevular
            .FirstOrDefaultAsync(r =>
                r.VeterinerId == veterinerId &&
                (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) &&
                r.BaslangicTarihSaati < bitisTarihSaati &&
                r.BitisTarihSaati > baslangicTarihSaati);

        if (cakisanRandevu != null)
        {
            return IslemSonucu<Randevu>.Hata(
                $"{veteriner.AdSoyad} için {cakisanRandevu.BaslangicTarihSaati:dd.MM.yyyy HH:mm} - {cakisanRandevu.BitisTarihSaati:HH:mm} saatleri arasında çakışan başka bir randevu bulunmaktadır.");
        }

        // 5. Aynı evcil hayvan için çakışma kontrolü
        var hayvanCakismasi = await _db.Randevular
            .AnyAsync(r =>
                r.EvcilHayvanId == evcilHayvanId &&
                (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) &&
                r.BaslangicTarihSaati < bitisTarihSaati &&
                r.BitisTarihSaati > baslangicTarihSaati);

        if (hayvanCakismasi)
        {
            return IslemSonucu<Randevu>.Hata($"{hayvan.Ad} için bu saat aralığında zaten aktif bir randevu mevcuttur.");
        }

        var yeniRandevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            BaslangicTarihSaati = baslangicTarihSaati,
            BitisTarihSaati = bitisTarihSaati,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturulmaTarihi = DateTime.Now
        };

        _db.Randevular.Add(yeniRandevu);
        await _db.SaveChangesAsync();

        yeniRandevu.EvcilHayvan = hayvan;
        yeniRandevu.Hizmet = hizmet;
        yeniRandevu.Veteriner = veteriner;

        return IslemSonucu<Randevu>.Tamam(yeniRandevu, "Randevu talebiniz oluşturuldu ve onay bekliyor.");
    }

    public async Task<List<Randevu>> RandevulariGetirAsync(
        string kullaniciId,
        bool adminMi,
        bool veterinerMi,
        RandevuDurumu? durum = null,
        string? arama = null,
        DateTime? tarih = null)
    {
        var sorgu = _db.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (!adminMi)
        {
            if (veterinerMi)
            {
                sorgu = sorgu.Where(r => r.Veteriner != null && r.Veteriner.AppUserId == kullaniciId);
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.AppUserId == kullaniciId);
            }
        }

        if (durum.HasValue)
        {
            sorgu = sorgu.Where(r => r.Durum == durum.Value);
        }

        if (tarih.HasValue)
        {
            var gunBaslangic = tarih.Value.Date;
            var gunBitis = gunBaslangic.AddDays(1);
            sorgu = sorgu.Where(r => r.BaslangicTarihSaati >= gunBaslangic && r.BaslangicTarihSaati < gunBitis);
        }

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var kelime = arama.Trim().ToLower();
            sorgu = sorgu.Where(r =>
                (r.EvcilHayvan != null && r.EvcilHayvan.Ad.ToLower().Contains(kelime)) ||
                (r.EvcilHayvan != null && r.EvcilHayvan.Sahip != null && r.EvcilHayvan.Sahip.AdSoyad.ToLower().Contains(kelime)) ||
                (r.Hizmet != null && r.Hizmet.Ad.ToLower().Contains(kelime)) ||
                (r.Veteriner != null && r.Veteriner.AdSoyad.ToLower().Contains(kelime)));
        }

        return await sorgu
            .OrderByDescending(r => r.BaslangicTarihSaati)
            .ToListAsync();
    }

    public async Task<Randevu?> RandevuGetirAsync(int id)
    {
        return await _db.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public bool RandevuErisimYetkisiVarMi(Randevu randevu, string kullaniciId, bool adminMi, bool veterinerMi)
    {
        if (adminMi) return true;
        if (veterinerMi && randevu.Veteriner?.AppUserId == kullaniciId) return true;
        if (randevu.EvcilHayvan?.AppUserId == kullaniciId) return true;
        return false;
    }

    public async Task<IslemSonucu<Randevu>> RandevuDurumGuncelleAsync(
        int randevuId,
        RandevuDurumu yeniDurum,
        string? muayeneNotu,
        string kullaniciId,
        bool adminMi)
    {
        var randevu = await RandevuGetirAsync(randevuId);
        if (randevu == null)
            return IslemSonucu<Randevu>.Hata("Randevu bulunamadı.");

        if (!adminMi && randevu.Veteriner?.AppUserId != kullaniciId)
            return IslemSonucu<Randevu>.Hata("Bu randevuyu güncelleme yetkiniz bulunmamaktadır.");

        // Eğer reddedilmiş bir randevu tekrar onaylanmak istenirse çakışma kontrolü yap
        if (yeniDurum == RandevuDurumu.Onaylandi && randevu.Durum == RandevuDurumu.Reddedildi)
        {
            var cakisma = await _db.Randevular.AnyAsync(r =>
                r.Id != randevu.Id &&
                r.VeterinerId == randevu.VeterinerId &&
                (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) &&
                r.BaslangicTarihSaati < randevu.BitisTarihSaati &&
                r.BitisTarihSaati > randevu.BaslangicTarihSaati);

            if (cakisma)
                return IslemSonucu<Randevu>.Hata("Bu saat aralığında çakışan başka bir randevu bulunduğu için onaylanamadı.");
        }

        randevu.Durum = yeniDurum;
        if (muayeneNotu != null)
        {
            randevu.MuayeneNotu = string.IsNullOrWhiteSpace(muayeneNotu) ? null : muayeneNotu.Trim();
        }

        await _db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu, "Randevu durumu başarıyla güncellendi.");
    }

    public async Task<IslemSonucu<bool>> RandevuIptalEtAsync(int randevuId, string kullaniciId, bool adminMi)
    {
        var randevu = await RandevuGetirAsync(randevuId);
        if (randevu == null)
            return IslemSonucu<bool>.Hata("Randevu bulunamadı.");

        if (!adminMi && randevu.EvcilHayvan?.AppUserId != kullaniciId)
            return IslemSonucu<bool>.Hata("Bu randevuyu iptal etme yetkiniz yok.");

        if (!adminMi && randevu.Durum == RandevuDurumu.Tamamlandi)
            return IslemSonucu<bool>.Hata("Tamamlanmış bir randevu silinemez.");

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        return IslemSonucu<bool>.Tamam(true, "Randevu başarıyla iptal edildi.");
    }

    public async Task<List<HizmetCiroRaporuDto>> HizmetCiroRaporuGetirAsync(
        DateTime? baslangic = null,
        DateTime? bitis = null)
    {
        var hizmetler = await _db.Hizmetler
            .Include(h => h.Randevular)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        var rapor = hizmetler.Select(h =>
        {
            var filtrelenmis = h.Randevular.AsEnumerable();
            if (baslangic.HasValue)
                filtrelenmis = filtrelenmis.Where(r => r.BaslangicTarihSaati.Date >= baslangic.Value.Date);
            if (bitis.HasValue)
                filtrelenmis = filtrelenmis.Where(r => r.BaslangicTarihSaati.Date <= bitis.Value.Date);

            var liste = filtrelenmis.ToList();

            return new HizmetCiroRaporuDto
            {
                HizmetId = h.Id,
                HizmetAdi = h.Ad,
                ToplamRandevuSayisi = liste.Count,
                BekleyenSayisi = liste.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                OnaylananSayisi = liste.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                TamamlananSayisi = liste.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                ReddedilenSayisi = liste.Count(r => r.Durum == RandevuDurumu.Reddedildi),
                AktifVeTamamlananCiro = liste
                    .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                    .Sum(r => r.Ucret),
                TamamlananCiro = liste
                    .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
                    .Sum(r => r.Ucret)
            };
        }).ToList();

        return rapor;
    }

    public async Task<DashboardViewModel> DashboardOzetiGetirAsync()
    {
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);
        var asiSiniri = bugun.AddDays(30);

        var randevular = await _db.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .OrderByDescending(r => r.BaslangicTarihSaati)
            .ToListAsync();

        var yaklasanAsilar = await _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
                .ThenInclude(e => e!.Sahip)
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date <= asiSiniri)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Take(6)
            .ToListAsync();

        return new DashboardViewModel
        {
            ToplamKlinik = await _db.Klinikler.CountAsync(),
            ToplamHizmet = await _db.Hizmetler.CountAsync(),
            ToplamVeteriner = await _db.Veterinerler.CountAsync(),
            ToplamEvcilHayvan = await _db.EvcilHayvanlar.CountAsync(),
            ToplamKullanici = await _db.Users.CountAsync(),
            ToplamRandevu = randevular.Count,
            BugunkuRandevu = randevular.Count(r => r.BaslangicTarihSaati >= bugun && r.BaslangicTarihSaati < yarin),
            BekleyenRandevu = randevular.Count(r => r.Durum == RandevuDurumu.Bekliyor),
            OnaylananRandevu = randevular.Count(r => r.Durum == RandevuDurumu.Onaylandi),
            TamamlananRandevu = randevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
            TamamlananCiro = randevular
                .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
                .Sum(r => r.Ucret),
            AktifVeTamamlananCiro = randevular
                .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                .Sum(r => r.Ucret),
            SonRandevular = randevular.Take(6).ToList(),
            YaklasanAsilar = yaklasanAsilar
        };
    }

    public static RandevuSonucDto DtoyaDonustur(Randevu r) => new()
    {
        Id = r.Id,
        EvcilHayvanId = r.EvcilHayvanId,
        EvcilHayvanAdi = r.EvcilHayvan?.Ad ?? "-",
        HizmetId = r.HizmetId,
        HizmetAdi = r.Hizmet?.Ad ?? "-",
        VeterinerId = r.VeterinerId,
        VeterinerAdSoyad = r.Veteriner?.AdSoyad ?? "-",
        BaslangicTarihSaati = r.BaslangicTarihSaati,
        BitisTarihSaati = r.BitisTarihSaati,
        Ucret = r.Ucret,
        Durum = r.Durum.ToString(),
        MuayeneNotu = r.MuayeneNotu
    };
}
