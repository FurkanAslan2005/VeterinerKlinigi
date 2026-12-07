using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

public class HomeController : Controller
{
    private readonly KlinikServisi _klinikServisi;
    private readonly VeterinerServisi _veterinerServisi;
    private readonly EvcilHayvanServisi _evcilHayvanServisi;

    public HomeController(
        KlinikServisi klinikServisi,
        VeterinerServisi veterinerServisi,
        EvcilHayvanServisi evcilHayvanServisi)
    {
        _klinikServisi = klinikServisi;
        _veterinerServisi = veterinerServisi;
        _evcilHayvanServisi = evcilHayvanServisi;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Klinikler = await _klinikServisi.TumKlinikleriGetirAsync();
        ViewBag.Hizmetler = await _klinikServisi.TumHizmetleriGetirAsync();
        ViewBag.Veterinerler = await _veterinerServisi.TumVeterinerleriGetirAsync();

        if (User.Identity?.IsAuthenticated == true && (User.IsInRole("Uye") || User.IsInRole("Admin")))
        {
            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var adminMi = User.IsInRole("Admin");
            ViewBag.YaklasanAsilar = await _evcilHayvanServisi.YaklasanAsilariGetirAsync(kullaniciId, adminMi, 30);
        }

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
