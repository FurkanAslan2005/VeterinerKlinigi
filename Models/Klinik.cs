using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120, ErrorMessage = "Klinik adı en fazla 120 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres alanı zorunludur.")]
    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon alanı zorunludur.")]
    [StringLength(25, ErrorMessage = "Telefon en fazla 25 karakter olabilir.")]
    public string Telefon { get; set; } = string.Empty;

    public TimeSpan AcilisSaati { get; set; } = new(8, 30, 0);

    public TimeSpan KapanisSaati { get; set; } = new(19, 0, 0);

    public List<Hizmet> Hizmetler { get; set; } = new();
}
