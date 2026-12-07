using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class EvcilHayvanServisi
{
    private readonly UygulamaDbContext _db;

    public EvcilHayvanServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<List<EvcilHayvan>> HayvanlariGetirAsync(string kullaniciId, bool adminMi)
    {
        var sorgu = _db.EvcilHayvanlar
            .Include(e => e.Sahip)
            .Include(e => e.AsiKayitlari)
            .AsQueryable();

        if (!adminMi)
        {
            sorgu = sorgu.Where(e => e.AppUserId == kullaniciId);
        }

        return await sorgu.OrderBy(e => e.Ad).ToListAsync();
    }

    public async Task<EvcilHayvan?> HayvanGetirAsync(int id)
    {
        return await _db.EvcilHayvanlar
            .Include(e => e.Sahip)
            .Include(e => e.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
            .Include(e => e.Randevular.OrderByDescending(r => r.BaslangicTarihSaati))
                .ThenInclude(r => r.Hizmet)
            .Include(e => e.Randevular)
                .ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public bool HayvanErisimYetkisiVarMi(EvcilHayvan hayvan, string kullaniciId, bool adminMi)
    {
        return adminMi || string.Equals(hayvan.AppUserId, kullaniciId, StringComparison.Ordinal);
    }

    public async Task HayvanEkleAsync(EvcilHayvan hayvan)
    {
        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> HayvanGuncelleAsync(EvcilHayvan hayvan)
    {
        var mevcut = await _db.EvcilHayvanlar.FindAsync(hayvan.Id);
        if (mevcut == null) return false;

        mevcut.Ad = hayvan.Ad;
        mevcut.Tur = hayvan.Tur;
        mevcut.Irk = hayvan.Irk;
        mevcut.DogumTarihi = hayvan.DogumTarihi;
        mevcut.Kilo = hayvan.Kilo;
        if (!string.IsNullOrWhiteSpace(hayvan.FotografYolu))
        {
            mevcut.FotografYolu = hayvan.FotografYolu;
        }

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> HayvanSilAsync(int id)
    {
        var mevcut = await _db.EvcilHayvanlar.FindAsync(id);
        if (mevcut == null) return false;

        _db.EvcilHayvanlar.Remove(mevcut);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<string?> FotografKaydetAsync(IFormFile? dosya, string webRootPath)
    {
        if (dosya == null || dosya.Length == 0)
            return null;

        var izinliUzantilar = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!izinliUzantilar.Contains(uzanti))
            throw new InvalidOperationException("Sadece .jpg, .jpeg, .png veya .webp formatında fotoğraf yükleyebilirsiniz.");

        if (dosya.Length > 5 * 1024 * 1024)
            throw new InvalidOperationException("Fotoğraf boyutu en fazla 5 MB olabilir.");

        var yuklemeKlasoru = Path.Combine(webRootPath, "uploads");
        Directory.CreateDirectory(yuklemeKlasoru);

        var dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
        var tamYol = Path.Combine(yuklemeKlasoru, dosyaAdi);

        await using var akis = new FileStream(tamYol, FileMode.Create);
        await dosya.CopyToAsync(akis);

        return $"/uploads/{dosyaAdi}";
    }

    // --- Aşı Kayıtları ---

    public async Task<List<AsiKaydi>> AsiKayitlariniGetirAsync(string kullaniciId, bool adminMi, int? evcilHayvanId = null)
    {
        var sorgu = _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
                .ThenInclude(e => e!.Sahip)
            .AsQueryable();

        if (!adminMi)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.AppUserId == kullaniciId);
        }

        if (evcilHayvanId.HasValue)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
        }

        return await sorgu
            .OrderBy(a => a.SonrakiDozTarihi ?? DateTime.MaxValue)
            .ThenByDescending(a => a.YapildigiTarih)
            .ToListAsync();
    }

    public async Task<List<AsiKaydi>> YaklasanAsilariGetirAsync(string kullaniciId, bool adminMi, int gunAraligi = 30)
    {
        var bugun = DateTime.Today;
        var sinir = bugun.AddDays(gunAraligi);

        var sorgu = _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date <= sinir);

        if (!adminMi)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.AppUserId == kullaniciId);
        }

        return await sorgu
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToListAsync();
    }

    public async Task<AsiKaydi?> AsiKaydiGetirAsync(int id)
    {
        return await _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task AsiKaydiEkleAsync(AsiKaydi asiKaydi)
    {
        _db.AsiKayitlari.Add(asiKaydi);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> AsiKaydiGuncelleAsync(AsiKaydi asiKaydi)
    {
        var mevcut = await _db.AsiKayitlari.FindAsync(asiKaydi.Id);
        if (mevcut == null) return false;

        mevcut.EvcilHayvanId = asiKaydi.EvcilHayvanId;
        mevcut.AsiAdi = asiKaydi.AsiAdi;
        mevcut.YapildigiTarih = asiKaydi.YapildigiTarih;
        mevcut.SonrakiDozTarihi = asiKaydi.SonrakiDozTarihi;
        mevcut.Not = asiKaydi.Not;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AsiKaydiSilAsync(int id)
    {
        var mevcut = await _db.AsiKayitlari.FindAsync(id);
        if (mevcut == null) return false;

        _db.AsiKayitlari.Remove(mevcut);
        await _db.SaveChangesAsync();
        return true;
    }

    // --- REST API & MCP için Aşı Takvimi DTO ---

    public async Task<(bool Bulundu, bool Yetkili, HayvanAsiTakvimiDto? Veri)> HayvanAsiTakvimiGetirAsync(
        int evcilHayvanId,
        string kullaniciId,
        bool adminMi)
    {
        var hayvan = await _db.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

        if (hayvan == null)
            return (false, true, null);

        if (!HayvanErisimYetkisiVarMi(hayvan, kullaniciId, adminMi))
            return (true, false, null);

        return (true, true, AsiTakvimiDtoOlustur(hayvan));
    }

    public async Task<List<HayvanAsiTakvimiDto>> HayvanAdiIleAsiTakvimiGetirAsync(
        string hayvanAdi,
        string kullaniciId,
        bool adminMi)
    {
        var aranan = (hayvanAdi ?? string.Empty).Trim().ToLower();

        var sorgu = _db.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .AsQueryable();

        if (!adminMi)
        {
            sorgu = sorgu.Where(e => e.AppUserId == kullaniciId);
        }

        if (!string.IsNullOrWhiteSpace(aranan))
        {
            sorgu = sorgu.Where(e => e.Ad.ToLower().Contains(aranan));
        }

        var hayvanlar = await sorgu.OrderBy(e => e.Ad).ToListAsync();
        return hayvanlar.Select(AsiTakvimiDtoOlustur).ToList();
    }

    private static HayvanAsiTakvimiDto AsiTakvimiDtoOlustur(EvcilHayvan hayvan)
    {
        var bugun = DateTime.Today;

        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiKaydiDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Not = a.Not,
                KalanGun = a.SonrakiDozTarihi.HasValue ? (a.SonrakiDozTarihi.Value.Date - bugun).Days : null
            })
            .ToList();

        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiKaydiDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Not = a.Not,
                KalanGun = (a.SonrakiDozTarihi!.Value.Date - bugun).Days
            })
            .ToList();

        return new HayvanAsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            HayvanAdi = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            GecmisAsilar = gecmis,
            YaklasanAsilar = yaklasan
        };
    }
}
