using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerController : Controller
{
    private readonly VeterinerServisi _veterinerServisi;
    private readonly KlinikServisi _klinikServisi;
    private readonly UserManager<AppUser> _kullaniciYoneticisi;

    public VeterinerController(
        VeterinerServisi veterinerServisi,
        KlinikServisi klinikServisi,
        UserManager<AppUser> kullaniciYoneticisi)
    {
        _veterinerServisi = veterinerServisi;
        _klinikServisi = klinikServisi;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    public async Task<IActionResult> Index(string? arama = null, int? hizmetId = null, string? gun = null)
    {
        var veterinerler = await _veterinerServisi.VeterinerleriAraAsync(arama, hizmetId, gun);
        await FormVerileriniYukleAsync();
        ViewBag.Arama = arama;
        ViewBag.SeciliHizmetId = hizmetId;
        ViewBag.SeciliGun = gun;
        return View(veterinerler);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        await FormVerileriniYukleAsync();
        return View(new VeterinerViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FormVerileriniYukleAsync();
            return View(model);
        }

        string? appUserId = null;
        if (!string.IsNullOrWhiteSpace(model.GirisEposta))
        {
            var mevcutKullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.GirisEposta);
            if (mevcutKullanici != null)
            {
                ModelState.AddModelError(nameof(model.GirisEposta), "Bu e-posta adresi zaten sistemde kayıtlı.");
                await FormVerileriniYukleAsync();
                return View(model);
            }

            var yeniKullanici = new AppUser
            {
                UserName = model.GirisEposta,
                Email = model.GirisEposta,
                AdSoyad = model.AdSoyad,
                EmailConfirmed = true
            };

            var kullaniciSonucu = await _kullaniciYoneticisi.CreateAsync(yeniKullanici, model.GirisSifre!);
            if (!kullaniciSonucu.Succeeded)
            {
                foreach (var hata in kullaniciSonucu.Errors)
                    ModelState.AddModelError(string.Empty, hata.Description);

                await FormVerileriniYukleAsync();
                return View(model);
            }

            await _kullaniciYoneticisi.AddToRoleAsync(yeniKullanici, "Veteriner");
            appUserId = yeniKullanici.Id;
        }

        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad,
            UzmanlikAlani = model.UzmanlikAlani,
            MusaitlikGunleri = string.Join(",", model.SeciliGunler),
            BaslangicSaati = model.BaslangicSaati,
            BitisSaati = model.BitisSaati,
            AppUserId = appUserId
        };

        await _veterinerServisi.VeterinerEkleAsync(veteriner, model.SeciliHizmetIdleri);
        TempData["Basari"] = "Veteriner hekim başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await _veterinerServisi.VeterinerGetirAsync(id);
        if (veteriner == null) return NotFound();

        await FormVerileriniYukleAsync();
        var model = new VeterinerViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            UzmanlikAlani = veteriner.UzmanlikAlani,
            SeciliGunler = veteriner.MusaitlikGunleri
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList(),
            BaslangicSaati = veteriner.BaslangicSaati,
            BitisSaati = veteriner.BitisSaati,
            SeciliHizmetIdleri = veteriner.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList(),
            GirisEposta = veteriner.AppUser?.Email
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid)
        {
            await FormVerileriniYukleAsync();
            return View(model);
        }

        var veteriner = new Veteriner
        {
            Id = model.Id,
            AdSoyad = model.AdSoyad,
            UzmanlikAlani = model.UzmanlikAlani,
            MusaitlikGunleri = string.Join(",", model.SeciliGunler),
            BaslangicSaati = model.BaslangicSaati,
            BitisSaati = model.BitisSaati
        };

        var guncellendi = await _veterinerServisi.VeterinerGuncelleAsync(veteriner, model.SeciliHizmetIdleri);
        if (!guncellendi) return NotFound();

        TempData["Basari"] = "Veteriner bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var (basarili, mesaj) = await _veterinerServisi.VeterinerSilAsync(id);
        TempData[basarili ? "Basari" : "Hata"] = mesaj;
        return RedirectToAction(nameof(Index));
    }

    private async Task FormVerileriniYukleAsync()
    {
        ViewBag.Hizmetler = await _klinikServisi.TumHizmetleriGetirAsync();
        ViewBag.TumGunler = GunYardimcisi.TumGunler;
    }
}
