using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class KlinikServisi
{
    private readonly UygulamaDbContext _db;

    public KlinikServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<List<Klinik>> TumKlinikleriGetirAsync()
    {
        return await _db.Klinikler
            .Include(k => k.Hizmetler)
            .OrderBy(k => k.Ad)
            .ToListAsync();
    }

    public async Task<Klinik?> KlinikGetirAsync(int id)
    {
        return await _db.Klinikler
            .Include(k => k.Hizmetler)
            .FirstOrDefaultAsync(k => k.Id == id);
    }

    public async Task KlinikEkleAsync(Klinik klinik)
    {
        _db.Klinikler.Add(klinik);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> KlinikGuncelleAsync(Klinik klinik)
    {
        var mevcut = await _db.Klinikler.FindAsync(klinik.Id);
        if (mevcut == null) return false;

        mevcut.Ad = klinik.Ad;
        mevcut.Adres = klinik.Adres;
        mevcut.Telefon = klinik.Telefon;
        mevcut.AcilisSaati = klinik.AcilisSaati;
        mevcut.KapanisSaati = klinik.KapanisSaati;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(bool Basarili, string Mesaj)> KlinikSilAsync(int id)
    {
        var klinik = await _db.Klinikler
            .Include(k => k.Hizmetler)
            .ThenInclude(h => h.Randevular)
            .FirstOrDefaultAsync(k => k.Id == id);

        if (klinik == null)
            return (false, "Klinik bulunamadı.");

        if (klinik.Hizmetler.Any(h => h.Randevular.Any()))
            return (false, "Bu kliniğe bağlı hizmetlerde kayıtlı randevular bulunduğu için silinemez.");

        _db.Klinikler.Remove(klinik);
        await _db.SaveChangesAsync();
        return (true, "Klinik başarıyla silindi.");
    }

    public async Task<List<Hizmet>> TumHizmetleriGetirAsync()
    {
        return await _db.Hizmetler
            .Include(h => h.Klinik)
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    public async Task<List<Hizmet>> HizmetleriAraAsync(string? arama = null, int? klinikId = null)
    {
        var sorgu = _db.Hizmetler
            .Include(h => h.Klinik)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var kelime = arama.Trim().ToLower();
            sorgu = sorgu.Where(h =>
                h.Ad.ToLower().Contains(kelime) ||
                (h.Aciklama != null && h.Aciklama.ToLower().Contains(kelime)));
        }

        if (klinikId.HasValue)
        {
            sorgu = sorgu.Where(h => h.KlinikId == klinikId.Value);
        }

        return await sorgu.OrderBy(h => h.Ad).ToListAsync();
    }

    public async Task<Hizmet?> HizmetGetirAsync(int id)
    {
        return await _db.Hizmetler
            .Include(h => h.Klinik)
            .Include(h => h.VeterinerHizmetler)
                .ThenInclude(vh => vh.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task HizmetEkleAsync(Hizmet hizmet)
    {
        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> HizmetGuncelleAsync(Hizmet hizmet)
    {
        var mevcut = await _db.Hizmetler.FindAsync(hizmet.Id);
        if (mevcut == null) return false;

        mevcut.Ad = hizmet.Ad;
        mevcut.Aciklama = hizmet.Aciklama;
        mevcut.SureDakika = hizmet.SureDakika;
        mevcut.Ucret = hizmet.Ucret;
        mevcut.KlinikId = hizmet.KlinikId;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(bool Basarili, string Mesaj)> HizmetSilAsync(int id)
    {
        var hizmet = await _db.Hizmetler
            .Include(h => h.Randevular)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet == null)
            return (false, "Hizmet bulunamadı.");

        if (hizmet.Randevular.Any())
            return (false, "Bu hizmete ait randevu kayıtları bulunduğu için silinemez.");

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        return (true, "Hizmet başarıyla silindi.");
    }
}
