using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Uye,Admin")]
public class AsiKaydiController : Controller
{
    private readonly EvcilHayvanServisi _evcilHayvanServisi;

    public AsiKaydiController(EvcilHayvanServisi evcilHayvanServisi)
    {
        _evcilHayvanServisi = evcilHayvanServisi;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool AdminMi => User.IsInRole("Admin");

    public async Task<IActionResult> Index(int? evcilHayvanId = null)
    {
        if (evcilHayvanId.HasValue)
        {
            var hayvan = await _evcilHayvanServisi.HayvanGetirAsync(evcilHayvanId.Value);
            if (hayvan == null) return NotFound();
            if (!_evcilHayvanServisi.HayvanErisimYetkisiVarMi(hayvan, KullaniciId, AdminMi))
                return Forbid();
        }

        var asilar = await _evcilHayvanServisi.AsiKayitlariniGetirAsync(KullaniciId, AdminMi, evcilHayvanId);
        ViewBag.YaklasanAsilar = await _evcilHayvanServisi.YaklasanAsilariGetirAsync(KullaniciId, AdminMi, 30);
        ViewBag.SeciliHayvanId = evcilHayvanId;
        await HayvanlariYukleAsync(evcilHayvanId);
        return View(asilar);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle(int? evcilHayvanId = null)
    {
        if (evcilHayvanId.HasValue)
        {
            var hayvan = await _evcilHayvanServisi.HayvanGetirAsync(evcilHayvanId.Value);
            if (hayvan == null) return NotFound();
            if (!_evcilHayvanServisi.HayvanErisimYetkisiVarMi(hayvan, KullaniciId, AdminMi))
                return Forbid();
        }

        await HayvanlariYukleAsync(evcilHayvanId);
        return View(new AsiKaydiViewModel
        {
            EvcilHayvanId = evcilHayvanId ?? 0
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiKaydiViewModel model)
    {
        var hayvan = await _evcilHayvanServisi.HayvanGetirAsync(model.EvcilHayvanId);
        if (hayvan == null)
        {
            ModelState.AddModelError(nameof(model.EvcilHayvanId), "Seçilen evcil hayvan bulunamadı.");
        }
        else if (!_evcilHayvanServisi.HayvanErisimYetkisiVarMi(hayvan, KullaniciId, AdminMi))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            await HayvanlariYukleAsync(model.EvcilHayvanId);
            return View(model);
        }

        var kayit = new AsiKaydi
        {
            EvcilHayvanId = model.EvcilHayvanId,
            AsiAdi = model.AsiAdi,
            YapildigiTarih = model.YapildigiTarih,
            SonrakiDozTarihi = model.SonrakiDozTarihi,
            Not = model.Not
        };

        await _evcilHayvanServisi.AsiKaydiEkleAsync(kayit);
        TempData["Basari"] = "Aşı kaydı başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await _evcilHayvanServisi.AsiKaydiGetirAsync(id);
        if (kayit == null || kayit.EvcilHayvan == null) return NotFound();

        if (!_evcilHayvanServisi.HayvanErisimYetkisiVarMi(kayit.EvcilHayvan, KullaniciId, AdminMi))
            return Forbid();

        await HayvanlariYukleAsync(kayit.EvcilHayvanId);
        var model = new AsiKaydiViewModel
        {
            Id = kayit.Id,
            EvcilHayvanId = kayit.EvcilHayvanId,
            AsiAdi = kayit.AsiAdi,
            YapildigiTarih = kayit.YapildigiTarih,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi,
            Not = kayit.Not
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydiViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var mevcut = await _evcilHayvanServisi.AsiKaydiGetirAsync(id);
        if (mevcut == null || mevcut.EvcilHayvan == null) return NotFound();

        if (!_evcilHayvanServisi.HayvanErisimYetkisiVarMi(mevcut.EvcilHayvan, KullaniciId, AdminMi))
            return Forbid();

        var hedefHayvan = await _evcilHayvanServisi.HayvanGetirAsync(model.EvcilHayvanId);
        if (hedefHayvan == null || !_evcilHayvanServisi.HayvanErisimYetkisiVarMi(hedefHayvan, KullaniciId, AdminMi))
            return Forbid();

        if (!ModelState.IsValid)
        {
            await HayvanlariYukleAsync(model.EvcilHayvanId);
            return View(model);
        }

        var guncelKayit = new AsiKaydi
        {
            Id = model.Id,
            EvcilHayvanId = model.EvcilHayvanId,
            AsiAdi = model.AsiAdi,
            YapildigiTarih = model.YapildigiTarih,
            SonrakiDozTarihi = model.SonrakiDozTarihi,
            Not = model.Not
        };

        await _evcilHayvanServisi.AsiKaydiGuncelleAsync(guncelKayit);
        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var mevcut = await _evcilHayvanServisi.AsiKaydiGetirAsync(id);
        if (mevcut == null || mevcut.EvcilHayvan == null) return NotFound();

        if (!_evcilHayvanServisi.HayvanErisimYetkisiVarMi(mevcut.EvcilHayvan, KullaniciId, AdminMi))
            return Forbid();

        await _evcilHayvanServisi.AsiKaydiSilAsync(id);
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task HayvanlariYukleAsync(int? seciliId = null)
    {
        var hayvanlar = await _evcilHayvanServisi.HayvanlariGetirAsync(KullaniciId, AdminMi);
        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", seciliId);
    }
}
