using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/asilar")]
[Authorize]
public class AsilarApiController : ControllerBase
{
    private readonly EvcilHayvanServisi _evcilHayvanServisi;

    public AsilarApiController(EvcilHayvanServisi evcilHayvanServisi)
    {
        _evcilHayvanServisi = evcilHayvanServisi;
    }

    // GET: api/asilar/evcil-hayvan/1
    [HttpGet("evcil-hayvan/{evcilHayvanId:int}")]
    [ProducesResponseType(typeof(HayvanAsiTakvimiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HayvanAsiTakvimiDto>> EvcilHayvanAsilari(int evcilHayvanId)
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var adminMi = User.IsInRole("Admin");

        var (bulundu, yetkili, veri) = await _evcilHayvanServisi.HayvanAsiTakvimiGetirAsync(
            evcilHayvanId, kullaniciId, adminMi);

        if (!bulundu)
            return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });

        if (!yetkili)
            return Forbid();

        return Ok(veri);
    }
}
