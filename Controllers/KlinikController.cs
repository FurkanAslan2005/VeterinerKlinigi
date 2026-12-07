using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class KlinikController : Controller
{
    private readonly KlinikServisi _klinikServisi;

    public KlinikController(KlinikServisi klinikServisi)
    {
        _klinikServisi = klinikServisi;
    }

    public async Task<IActionResult> Index()
    {
        var klinikler = await _klinikServisi.TumKlinikleriGetirAsync();
        return View(klinikler);
    }

    [HttpGet]
    public IActionResult Ekle()
    {
        return View(new KlinikViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(KlinikViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var klinik = new Klinik
        {
            Ad = model.Ad,
            Adres = model.Adres,
            Telefon = model.Telefon,
            AcilisSaati = model.AcilisSaati,
            KapanisSaati = model.KapanisSaati
        };

        await _klinikServisi.KlinikEkleAsync(klinik);
        TempData["Basari"] = "Klinik başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var klinik = await _klinikServisi.KlinikGetirAsync(id);
        if (klinik == null) return NotFound();

        var model = new KlinikViewModel
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, KlinikViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid)
            return View(model);

        var klinik = new Klinik
        {
            Id = model.Id,
            Ad = model.Ad,
            Adres = model.Adres,
            Telefon = model.Telefon,
            AcilisSaati = model.AcilisSaati,
            KapanisSaati = model.KapanisSaati
        };

        var guncellendi = await _klinikServisi.KlinikGuncelleAsync(klinik);
        if (!guncellendi) return NotFound();

        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var (basarili, mesaj) = await _klinikServisi.KlinikSilAsync(id);
        TempData[basarili ? "Basari" : "Hata"] = mesaj;
        return RedirectToAction(nameof(Index));
    }
}
