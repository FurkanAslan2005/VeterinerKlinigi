using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<AppUser> _kullaniciYoneticisi;
    private readonly SignInManager<AppUser> _girisYoneticisi;

    public HesapController(
        UserManager<AppUser> kullaniciYoneticisi,
        SignInManager<AppUser> girisYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new GirisViewModel { DonusUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta);
        if (kullanici == null)
        {
            ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
            return View(model);
        }

        var sonuc = await _girisYoneticisi.PasswordSignInAsync(
            kullanici, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

        if (sonuc.Succeeded)
        {
            TempData["Basari"] = $"Hoş geldiniz, {kullanici.AdSoyad}!";
            if (!string.IsNullOrWhiteSpace(model.DonusUrl) && Url.IsLocalUrl(model.DonusUrl))
            {
                return Redirect(model.DonusUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
        return View(model);
    }

    [HttpGet]
    public IActionResult KayitOl()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new KayitViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KayitOl(KayitViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var yeniKullanici = new AppUser
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            AdSoyad = model.AdSoyad,
            EmailConfirmed = true
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(yeniKullanici, model.Sifre);
        if (sonuc.Succeeded)
        {
            await _kullaniciYoneticisi.AddToRoleAsync(yeniKullanici, "Uye");
            await _girisYoneticisi.SignInAsync(yeniKullanici, isPersistent: false);

            TempData["Basari"] = "Kayıt işleminiz tamamlandı. Hoş geldiniz!";
            return RedirectToAction("Index", "Home");
        }

        foreach (var hata in sonuc.Errors)
        {
            ModelState.AddModelError(string.Empty, hata.Description);
        }
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _girisYoneticisi.SignOutAsync();
        TempData["Basari"] = "Başarıyla çıkış yaptınız.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult ErisimEngellendi()
    {
        return View();
    }
}
