using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/randevular")]
public class RandevularApiController : ControllerBase
{
    private readonly RandevuServisi _randevuServisi;

    public RandevularApiController(RandevuServisi randevuServisi)
    {
        _randevuServisi = randevuServisi;
    }

    // GET: api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-05
    [HttpGet("uygun-saatler")]
    [ProducesResponseType(typeof(List<UygunSaatlerDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<UygunSaatlerDto>>> UygunSaatler(
        [FromQuery] int hizmetId,
        [FromQuery] DateTime? tarih,
        [FromQuery] int? veterinerId = null)
    {
        if (hizmetId <= 0 || !tarih.HasValue)
            return BadRequest(new { mesaj = "Geçerli bir hizmetId ve tarih parametresi gönderilmelidir." });

        var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih.Value, veterinerId);
        if (!sonuc.Basarili)
        {
            if (sonuc.Mesaj.Contains("bulunamadı", StringComparison.OrdinalIgnoreCase))
                return NotFound(new { mesaj = sonuc.Mesaj });

            return BadRequest(new { mesaj = sonuc.Mesaj });
        }

        return Ok(sonuc.Veri);
    }

    // GET: api/randevular/5
    [HttpGet("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(RandevuSonucDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuSonucDto>> Detay(int id)
    {
        var randevu = await _randevuServisi.RandevuGetirAsync(id);
        if (randevu == null)
            return NotFound(new { mesaj = "Randevu bulunamadı." });

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var adminMi = User.IsInRole("Admin");
        var veterinerMi = User.IsInRole("Veteriner");

        if (!_randevuServisi.RandevuErisimYetkisiVarMi(randevu, kullaniciId, adminMi, veterinerMi))
            return Forbid();

        return Ok(RandevuServisi.DtoyaDonustur(randevu));
    }

    // POST: api/randevular
    [HttpPost]
    [Authorize(Roles = "Uye,Admin")]
    [ProducesResponseType(typeof(RandevuSonucDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RandevuSonucDto>> Olustur([FromBody] RandevuOlusturIstekDto istek)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var adminMi = User.IsInRole("Admin");

        var sonuc = await _randevuServisi.RandevuOlusturAsync(
            istek.EvcilHayvanId,
            istek.HizmetId,
            istek.VeterinerId,
            istek.BaslangicTarihSaati,
            kullaniciId,
            adminMi);

        if (!sonuc.Basarili || sonuc.Veri == null)
            return BadRequest(new { mesaj = sonuc.Mesaj });

        var dto = RandevuServisi.DtoyaDonustur(sonuc.Veri);
        return CreatedAtAction(nameof(Detay), new { id = dto.Id }, dto);
    }

    // GET: api/randevular/ciro-raporu?baslangic=2026-01-01&bitis=2026-12-31
    [HttpGet("ciro-raporu")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(List<HizmetCiroRaporuDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<HizmetCiroRaporuDto>>> CiroRaporu(
        [FromQuery] DateTime? baslangic = null,
        [FromQuery] DateTime? bitis = null)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis.Value.Date < baslangic.Value.Date)
            return BadRequest(new { mesaj = "Bitiş tarihi başlangıç tarihinden önce olamaz." });

        var rapor = await _randevuServisi.HizmetCiroRaporuGetirAsync(baslangic, bitis);
        return Ok(rapor);
    }
}
