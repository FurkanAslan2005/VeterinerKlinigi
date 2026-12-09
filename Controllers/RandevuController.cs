using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly RandevuServisi _randevuServisi;
    private readonly EvcilHayvanServisi _evcilHayvanServisi;
    private readonly KlinikServisi _klinikServisi;
    private readonly VeterinerServisi _veterinerServisi;

    public RandevuController(
        RandevuServisi randevuServisi,
        EvcilHayvanServisi evcilHayvanServisi,
        KlinikServisi klinikServisi,
        VeterinerServisi veterinerServisi)
    {
        _randevuServisi = randevuServisi;
        _evcilHayvanServisi = evcilHayvanServisi;
        _klinikServisi = klinikServisi;
        _veterinerServisi = veterinerServisi;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool AdminMi => User.IsInRole("Admin");
    private bool VeterinerMi => User.IsInRole("Veteriner");

    public async Task<IActionResult> Index(RandevuDurumu? durum = null, string? arama = null, DateTime? tarih = null)
    {
        var tumRandevular = await _randevuServisi.RandevulariGetirAsync(KullaniciId, AdminMi, VeterinerMi);
        ViewBag.ToplamSayi = tumRandevular.Count;
        ViewBag.BekleyenSayi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Bekliyor);
        ViewBag.OnaylananSayi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Onaylandi);
        ViewBag.TamamlananSayi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi);

        var filtrelenmis = (durum.HasValue || !string.IsNullOrWhiteSpace(arama) || tarih.HasValue)
            ? await _randevuServisi.RandevulariGetirAsync(KullaniciId, AdminMi, VeterinerMi, durum, arama, tarih)
            : tumRandevular;

        ViewBag.SeciliDurum = durum;
        ViewBag.Arama = arama;
        ViewBag.Tarih = tarih?.ToString("yyyy-MM-dd");
        return View(filtrelenmis);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _randevuServisi.RandevuGetirAsync(id);
        if (randevu == null) return NotFound();

        if (!_randevuServisi.RandevuErisimYetkisiVarMi(randevu, KullaniciId, AdminMi, VeterinerMi))
            return Forbid();

        return View(randevu);
    }

    [HttpGet]
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Olustur(int? hizmetId = null, int? evcilHayvanId = null)
    {
        await FormListeleriniYukleAsync(evcilHayvanId, hizmetId, null);
        var model = new RandevuOlusturViewModel
        {
            EvcilHayvanId = evcilHayvanId ?? 0,
            HizmetId = hizmetId ?? 0,
            Tarih = DateTime.Today.AddDays(1)
        };
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = "Uye,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(RandevuOlusturViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FormListeleriniYukleAsync(model.EvcilHayvanId, model.HizmetId, model.VeterinerId);
            return View(model);
        }

        if (!TimeSpan.TryParse(model.Saat, out var saat))
        {
            ModelState.AddModelError(nameof(model.Saat), "Geçerli bir saat giriniz.");
            await FormListeleriniYukleAsync(model.EvcilHayvanId, model.HizmetId, model.VeterinerId);
            return View(model);
        }

        var baslangic = model.Tarih.Date.Add(saat);
        var sonuc = await _randevuServisi.RandevuOlusturAsync(
            model.EvcilHayvanId,
            model.HizmetId,
            model.VeterinerId,
            baslangic,
            KullaniciId,
            AdminMi);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await FormListeleriniYukleAsync(model.EvcilHayvanId, model.HizmetId, model.VeterinerId);
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = "Veteriner,Admin")]
    public async Task<IActionResult> DurumGuncelle(int id)
    {
        var randevu = await _randevuServisi.RandevuGetirAsync(id);
        if (randevu == null) return NotFound();

        if (!AdminMi && randevu.Veteriner?.AppUserId != KullaniciId)
            return Forbid();

        ViewBag.Randevu = randevu;
        var model = new RandevuDurumGuncelleViewModel
        {
            Id = randevu.Id,
            Durum = randevu.Durum,
            MuayeneNotu = randevu.MuayeneNotu
        };
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = "Veteriner,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumGuncelle(int id, RandevuDurumGuncelleViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var randevu = await _randevuServisi.RandevuGetirAsync(id);
        if (randevu == null) return NotFound();

        if (!AdminMi && randevu.Veteriner?.AppUserId != KullaniciId)
            return Forbid();

        if (!ModelState.IsValid)
        {
            ViewBag.Randevu = randevu;
            return View(model);
        }

        var sonuc = await _randevuServisi.RandevuDurumGuncelleAsync(
            id, model.Durum, model.MuayeneNotu, KullaniciId, AdminMi);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            ViewBag.Randevu = randevu;
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Veteriner,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizliDurum(int id, RandevuDurumu durum)
    {
        var sonuc = await _randevuServisi.RandevuDurumGuncelleAsync(
            id, durum, null, KullaniciId, AdminMi);

        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Uye,Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var randevu = await _randevuServisi.RandevuGetirAsync(id);
        if (randevu == null) return NotFound();

        if (!AdminMi && randevu.EvcilHayvan?.AppUserId != KullaniciId)
            return Forbid();

        var sonuc = await _randevuServisi.RandevuIptalEtAsync(id, KullaniciId, AdminMi);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Rapor(DateTime? baslangic = null, DateTime? bitis = null)
    {
        var rapor = await _randevuServisi.HizmetCiroRaporuGetirAsync(baslangic, bitis);
        ViewBag.Baslangic = baslangic?.ToString("yyyy-MM-dd");
        ViewBag.Bitis = bitis?.ToString("yyyy-MM-dd");
        return View(rapor);
    }

    private async Task FormListeleriniYukleAsync(int? seciliHayvanId, int? seciliHizmetId, int? seciliVeterinerId)
    {
        var hayvanlar = await _evcilHayvanServisi.HayvanlariGetirAsync(KullaniciId, AdminMi);
        var hizmetler = await _klinikServisi.TumHizmetleriGetirAsync();
        var veterinerler = await _veterinerServisi.TumVeterinerleriGetirAsync();

        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", seciliHayvanId);
        ViewBag.Hizmetler = new SelectList(
            hizmetler.Select(h => new { h.Id, Ad = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N0} TL)" }),
            "Id", "Ad", seciliHizmetId);
        ViewBag.Veterinerler = new SelectList(
            veterinerler.Select(v => new { v.Id, Ad = $"{v.AdSoyad} ({v.UzmanlikAlani})" }),
            "Id", "Ad", seciliVeterinerId);
    }
}
