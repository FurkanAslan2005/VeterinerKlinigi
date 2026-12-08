using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class HizmetController : Controller
{
    private readonly KlinikServisi _klinikServisi;

    public HizmetController(KlinikServisi klinikServisi)
    {
        _klinikServisi = klinikServisi;
    }

    public async Task<IActionResult> Index(string? arama = null, int? klinikId = null)
    {
        var hizmetler = await _klinikServisi.HizmetleriAraAsync(arama, klinikId);
        await KlinikleriYukleAsync(klinikId);
        ViewBag.Arama = arama;
        ViewBag.SeciliKlinikId = klinikId;
        return View(hizmetler);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        await KlinikleriYukleAsync();
        return View(new HizmetViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HizmetViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await KlinikleriYukleAsync(model.KlinikId);
            return View(model);
        }

        var hizmet = new Hizmet
        {
            Ad = model.Ad,
            Aciklama = model.Aciklama,
            SureDakika = model.SureDakika,
            Ucret = model.Ucret,
            KlinikId = model.KlinikId
        };

        await _klinikServisi.HizmetEkleAsync(hizmet);
        TempData["Basari"] = "Hizmet başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _klinikServisi.HizmetGetirAsync(id);
        if (hizmet == null) return NotFound();

        await KlinikleriYukleAsync(hizmet.KlinikId);
        var model = new HizmetViewModel
        {
            Id = hizmet.Id,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            KlinikId = hizmet.KlinikId
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid)
        {
            await KlinikleriYukleAsync(model.KlinikId);
            return View(model);
        }

        var hizmet = new Hizmet
        {
            Id = model.Id,
            Ad = model.Ad,
            Aciklama = model.Aciklama,
            SureDakika = model.SureDakika,
            Ucret = model.Ucret,
            KlinikId = model.KlinikId
        };

        var guncellendi = await _klinikServisi.HizmetGuncelleAsync(hizmet);
        if (!guncellendi) return NotFound();

        TempData["Basari"] = "Hizmet bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var (basarili, mesaj) = await _klinikServisi.HizmetSilAsync(id);
        TempData[basarili ? "Basari" : "Hata"] = mesaj;
        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikleriYukleAsync(int? seciliKlinikId = null)
    {
        var klinikler = await _klinikServisi.TumKlinikleriGetirAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliKlinikId);
    }
}
