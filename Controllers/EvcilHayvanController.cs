using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Uye,Admin")]
public class EvcilHayvanController : Controller
{
    private readonly EvcilHayvanServisi _evcilHayvanServisi;
    private readonly KlinikServisi _klinikServisi;
    private readonly IWebHostEnvironment _ortam;

    public EvcilHayvanController(
        EvcilHayvanServisi evcilHayvanServisi,
        KlinikServisi klinikServisi,
        IWebHostEnvironment ortam)
    {
        _evcilHayvanServisi = evcilHayvanServisi;
        _klinikServisi = klinikServisi;
        _ortam = ortam;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool AdminMi => User.IsInRole("Admin");

    public async Task<IActionResult> Index()
    {
        var hayvanlar = await _evcilHayvanServisi.HayvanlariGetirAsync(KullaniciId, AdminMi);
        ViewBag.YaklasanAsilar = await _evcilHayvanServisi.YaklasanAsilariGetirAsync(KullaniciId, AdminMi, 30);
        return View(hayvanlar);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await _evcilHayvanServisi.HayvanGetirAsync(id);
        if (hayvan == null) return NotFound();

        if (!_evcilHayvanServisi.HayvanErisimYetkisiVarMi(hayvan, KullaniciId, AdminMi))
            return Forbid();

        return View(hayvan);
    }

    public async Task<IActionResult> AsiKarnesi(int id)
    {
        var hayvan = await _evcilHayvanServisi.HayvanGetirAsync(id);
        if (hayvan == null) return NotFound();

        if (!_evcilHayvanServisi.HayvanErisimYetkisiVarMi(hayvan, KullaniciId, AdminMi))
            return Forbid();

        var klinikler = await _klinikServisi.TumKlinikleriGetirAsync();
        ViewBag.Klinik = klinikler.FirstOrDefault();
        return View(hayvan);
    }

    [HttpGet]
    public IActionResult Ekle()
    {
        return View(new EvcilHayvanViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        string? fotografYolu = null;
        try
        {
            fotografYolu = await _evcilHayvanServisi.FotografKaydetAsync(model.Fotograf, _ortam.WebRootPath);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(nameof(model.Fotograf), ex.Message);
            return View(model);
        }

        var hayvan = new EvcilHayvan
        {
            Ad = model.Ad,
            Tur = model.Tur,
            Irk = model.Irk,
            DogumTarihi = model.DogumTarihi,
            Kilo = model.Kilo,
            FotografYolu = fotografYolu,
            AppUserId = KullaniciId
        };

        await _evcilHayvanServisi.HayvanEkleAsync(hayvan);
        TempData["Basari"] = $"{hayvan.Ad} başarıyla kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _evcilHayvanServisi.HayvanGetirAsync(id);
        if (hayvan == null) return NotFound();

        if (!_evcilHayvanServisi.HayvanErisimYetkisiVarMi(hayvan, KullaniciId, AdminMi))
            return Forbid();

        var model = new EvcilHayvanViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var mevcut = await _evcilHayvanServisi.HayvanGetirAsync(id);
        if (mevcut == null) return NotFound();

        if (!_evcilHayvanServisi.HayvanErisimYetkisiVarMi(mevcut, KullaniciId, AdminMi))
            return Forbid();

        if (!ModelState.IsValid)
        {
            model.MevcutFotografYolu = mevcut.FotografYolu;
            return View(model);
        }

        string? yeniFotografYolu = null;
        try
        {
            yeniFotografYolu = await _evcilHayvanServisi.FotografKaydetAsync(model.Fotograf, _ortam.WebRootPath);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(nameof(model.Fotograf), ex.Message);
            model.MevcutFotografYolu = mevcut.FotografYolu;
            return View(model);
        }

        var guncelHayvan = new EvcilHayvan
        {
            Id = model.Id,
            Ad = model.Ad,
            Tur = model.Tur,
            Irk = model.Irk,
            DogumTarihi = model.DogumTarihi,
            Kilo = model.Kilo,
            FotografYolu = yeniFotografYolu
        };

        await _evcilHayvanServisi.HayvanGuncelleAsync(guncelHayvan);
        TempData["Basari"] = "Evcil hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var mevcut = await _evcilHayvanServisi.HayvanGetirAsync(id);
        if (mevcut == null) return NotFound();

        if (!_evcilHayvanServisi.HayvanErisimYetkisiVarMi(mevcut, KullaniciId, AdminMi))
            return Forbid();

        await _evcilHayvanServisi.HayvanSilAsync(id);
        TempData["Basari"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
