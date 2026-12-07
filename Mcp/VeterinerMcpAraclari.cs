using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

[McpServerToolType]
[Authorize]
public class VeterinerMcpAraclari
{
    private readonly RandevuServisi _randevuServisi;
    private readonly EvcilHayvanServisi _evcilHayvanServisi;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true
    };

    public VeterinerMcpAraclari(
        RandevuServisi randevuServisi,
        EvcilHayvanServisi evcilHayvanServisi,
        IHttpContextAccessor httpContextAccessor)
    {
        _randevuServisi = randevuServisi;
        _evcilHayvanServisi = evcilHayvanServisi;
        _httpContextAccessor = httpContextAccessor;
    }

    private (string? KullaniciId, bool AdminMi) KullaniciBilgisiGetir()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return (null, false);

        var kullaniciId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var adminMi = user.IsInRole("Admin");
        return (kullaniciId, adminMi);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Authorize]
    [Description("Seçilen hizmet ve tarih için uygun veteriner hekimleri ve boş randevu saatlerini listeler.")]
    public async Task<string> UygunSaatlerAsync(
        [Description("Hizmet kimliği (HizmetId)")] int hizmetId,
        [Description("Randevu tarihi (yyyy-MM-dd)")] DateTime tarih)
    {
        var (kullaniciId, _) = KullaniciBilgisiGetir();
        if (string.IsNullOrEmpty(kullaniciId))
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." }, JsonAyarlari);

        var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih);
        if (!sonuc.Basarili)
            return JsonSerializer.Serialize(new { basarili = false, mesaj = sonuc.Mesaj }, JsonAyarlari);

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            mesaj = sonuc.Mesaj,
            uygunSaatler = sonuc.Veri
        }, JsonAyarlari);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Authorize]
    [Description("Giriş yapmış kullanıcının belirttiği evcil hayvanına ait geçmiş ve yaklaşan aşı takvimini döndürür.")]
    public async Task<string> AsiTakvimiAsync(
        [Description("Evcil hayvanın adı (Örn: Pamuk)")] string hayvanAdi)
    {
        var (kullaniciId, adminMi) = KullaniciBilgisiGetir();
        if (string.IsNullOrEmpty(kullaniciId))
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." }, JsonAyarlari);

        var takvim = await _evcilHayvanServisi.HayvanAdiIleAsiTakvimiGetirAsync(hayvanAdi, kullaniciId, adminMi);
        if (!takvim.Any())
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = $"'{hayvanAdi}' adına sahip size ait bir evcil hayvan bulunamadı."
            }, JsonAyarlari);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            hayvanlar = takvim
        }, JsonAyarlari);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Authorize]
    [Description("Giriş yapmış kullanıcının kendi evcil hayvanı için çakışma ve müsaitlik kontrolü yaparak yeni randevu oluşturur.")]
    public async Task<string> RandevuOlusturAsync(
        [Description("Evcil hayvan kimliği (EvcilHayvanId)")] int evcilHayvanId,
        [Description("Hizmet kimliği (HizmetId)")] int hizmetId,
        [Description("Veteriner hekim kimliği (VeterinerId)")] int veterinerId,
        [Description("Randevu başlangıç tarih ve saati (ISO 8601 formatında, örn: 2026-12-05T10:30:00)")] DateTime tarihSaat)
    {
        var (kullaniciId, adminMi) = KullaniciBilgisiGetir();
        if (string.IsNullOrEmpty(kullaniciId))
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." }, JsonAyarlari);

        var sonuc = await _randevuServisi.RandevuOlusturAsync(
            evcilHayvanId, hizmetId, veterinerId, tarihSaat, kullaniciId, adminMi);

        if (!sonuc.Basarili || sonuc.Veri == null)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = sonuc.Mesaj
            }, JsonAyarlari);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            mesaj = sonuc.Mesaj,
            randevu = RandevuServisi.DtoyaDonustur(sonuc.Veri)
        }, JsonAyarlari);
    }
}
