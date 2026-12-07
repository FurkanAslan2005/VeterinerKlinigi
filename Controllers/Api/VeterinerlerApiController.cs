using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly VeterinerServisi _veterinerServisi;

    public VeterinerlerApiController(VeterinerServisi veterinerServisi)
    {
        _veterinerServisi = veterinerServisi;
    }

    // GET: api/veterinerler?uzmanlik=Cerrahi&hizmetId=1&gun=Pazartesi&arama=Ayse
    [HttpGet]
    [ProducesResponseType(typeof(List<VeterinerDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(
        [FromQuery] string? uzmanlik = null,
        [FromQuery] int? hizmetId = null,
        [FromQuery] string? gun = null,
        [FromQuery] string? arama = null)
    {
        var sonuc = await _veterinerServisi.VeterinerleriFiltreleAsync(uzmanlik, hizmetId, gun, arama);
        return Ok(sonuc);
    }

    // GET: api/veterinerler/1
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(VeterinerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinerDto>> Detay(int id)
    {
        var veteriner = await _veterinerServisi.VeterinerDtoGetirAsync(id);
        if (veteriner == null)
            return NotFound(new { mesaj = "Veteriner hekim bulunamadı." });

        return Ok(veteriner);
    }
}
