using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class YonetimController : Controller
{
    private readonly RandevuServisi _randevuServisi;

    public YonetimController(RandevuServisi randevuServisi)
    {
        _randevuServisi = randevuServisi;
    }

    public async Task<IActionResult> Index()
    {
        var ozet = await _randevuServisi.DashboardOzetiGetirAsync();
        return View(ozet);
    }
}
