using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class VeterinerServisi
{
    private readonly UygulamaDbContext _db;

    public VeterinerServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<List<Veteriner>> TumVeterinerleriGetirAsync()
    {
        return await _db.Veterinerler
            .Include(v => v.AppUser)
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
    }

    public async Task<List<Veteriner>> VeterinerleriAraAsync(string? arama = null, int? hizmetId = null, string? gun = null)
    {
        var sorgu = _db.Veterinerler
            .Include(v => v.AppUser)
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var kelime = arama.Trim().ToLower();
            sorgu = sorgu.Where(v =>
                v.AdSoyad.ToLower().Contains(kelime) ||
                v.UzmanlikAlani.ToLower().Contains(kelime));
        }

        if (hizmetId.HasValue)
        {
            sorgu = sorgu.Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId.Value));
        }

        if (!string.IsNullOrWhiteSpace(gun))
        {
            var arananGun = gun.Trim().ToLower();
            sorgu = sorgu.Where(v => v.MusaitlikGunleri.ToLower().Contains(arananGun));
        }

        return await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
    }

    public async Task<Veteriner?> VeterinerGetirAsync(int id)
    {
        return await _db.Veterinerler
            .Include(v => v.AppUser)
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<Veteriner?> KullaniciIdIleVeterinerGetirAsync(string appUserId)
    {
        return await _db.Veterinerler
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .FirstOrDefaultAsync(v => v.AppUserId == appUserId);
    }

    public async Task<List<VeterinerDto>> VeterinerleriFiltreleAsync(
        string? uzmanlik = null,
        int? hizmetId = null,
        string? gun = null,
        string? arama = null)
    {
        var sorgu = _db.Veterinerler
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var arananUzmanlik = uzmanlik.Trim().ToLower();
            sorgu = sorgu.Where(v => v.UzmanlikAlani.ToLower().Contains(arananUzmanlik));
        }

        if (hizmetId.HasValue)
        {
            sorgu = sorgu.Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId.Value));
        }

        if (!string.IsNullOrWhiteSpace(gun))
        {
            var arananGun = gun.Trim().ToLower();
            sorgu = sorgu.Where(v => v.MusaitlikGunleri.ToLower().Contains(arananGun));
        }

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var kelime = arama.Trim().ToLower();
            sorgu = sorgu.Where(v =>
                v.AdSoyad.ToLower().Contains(kelime) ||
                v.UzmanlikAlani.ToLower().Contains(kelime));
        }

        var liste = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();

        return liste.Select(v => new VeterinerDto
        {
            Id = v.Id,
            AdSoyad = v.AdSoyad,
            UzmanlikAlani = v.UzmanlikAlani,
            MusaitlikGunleri = GunYardimcisi.GunleriFormatla(v.MusaitlikGunleri),
            BaslangicSaati = v.BaslangicSaati.ToString(@"hh\:mm"),
            BitisSaati = v.BitisSaati.ToString(@"hh\:mm"),
            Hizmetler = v.VeterinerHizmetler
                .Where(vh => vh.Hizmet != null)
                .Select(vh => vh.Hizmet!.Ad)
                .OrderBy(ad => ad)
                .ToList()
        }).ToList();
    }

    public async Task<VeterinerDto?> VeterinerDtoGetirAsync(int id)
    {
        var v = await VeterinerGetirAsync(id);
        if (v == null) return null;

        return new VeterinerDto
        {
            Id = v.Id,
            AdSoyad = v.AdSoyad,
            UzmanlikAlani = v.UzmanlikAlani,
            MusaitlikGunleri = GunYardimcisi.GunleriFormatla(v.MusaitlikGunleri),
            BaslangicSaati = v.BaslangicSaati.ToString(@"hh\:mm"),
            BitisSaati = v.BitisSaati.ToString(@"hh\:mm"),
            Hizmetler = v.VeterinerHizmetler
                .Where(vh => vh.Hizmet != null)
                .Select(vh => vh.Hizmet!.Ad)
                .OrderBy(ad => ad)
                .ToList()
        };
    }

    public async Task VeterinerEkleAsync(Veteriner veteriner, List<int> hizmetIdleri)
    {
        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();

        foreach (var hizmetId in hizmetIdleri.Distinct())
        {
            _db.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                VeterinerId = veteriner.Id,
                HizmetId = hizmetId
            });
        }
        await _db.SaveChangesAsync();
    }

    public async Task<bool> VeterinerGuncelleAsync(Veteriner veteriner, List<int> hizmetIdleri)
    {
        var mevcut = await _db.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .FirstOrDefaultAsync(v => v.Id == veteriner.Id);

        if (mevcut == null) return false;

        mevcut.AdSoyad = veteriner.AdSoyad;
        mevcut.UzmanlikAlani = veteriner.UzmanlikAlani;
        mevcut.MusaitlikGunleri = veteriner.MusaitlikGunleri;
        mevcut.BaslangicSaati = veteriner.BaslangicSaati;
        mevcut.BitisSaati = veteriner.BitisSaati;
        if (!string.IsNullOrWhiteSpace(veteriner.AppUserId))
        {
            mevcut.AppUserId = veteriner.AppUserId;
        }

        _db.VeterinerHizmetler.RemoveRange(mevcut.VeterinerHizmetler);
        foreach (var hizmetId in hizmetIdleri.Distinct())
        {
            _db.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                VeterinerId = mevcut.Id,
                HizmetId = hizmetId
            });
        }

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(bool Basarili, string Mesaj)> VeterinerSilAsync(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Randevular)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return (false, "Veteriner bulunamadı.");

        if (veteriner.Randevular.Any())
            return (false, "Bu veterinere ait randevu kayıtları bulunduğu için silinemez.");

        _db.Veterinerler.Remove(veteriner);
        await _db.SaveChangesAsync();
        return (true, "Veteriner başarıyla silindi.");
    }
}
