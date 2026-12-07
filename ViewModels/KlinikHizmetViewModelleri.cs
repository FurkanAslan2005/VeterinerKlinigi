using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

public class KlinikViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Klinik adı 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres alanı zorunludur.")]
    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon alanı zorunludur.")]
    [StringLength(25, ErrorMessage = "Telefon en fazla 25 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [Display(Name = "Açılış Saati")]
    public TimeSpan AcilisSaati { get; set; } = new(8, 30, 0);

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [Display(Name = "Kapanış Saati")]
    public TimeSpan KapanisSaati { get; set; } = new(19, 0, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (KapanisSaati <= AcilisSaati)
        {
            yield return new ValidationResult(
                "Kapanış saati, açılış saatinden sonra olmalıdır.",
                new[] { nameof(KapanisSaati) });
        }
    }
}

public class HizmetViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Hizmet adı 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Süre alanı zorunludur.")]
    [Range(10, 480, ErrorMessage = "Hizmet süresi 10 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; } = 30;

    [Required(ErrorMessage = "Ücret alanı zorunludur.")]
    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 TL arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; } = 500;

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
}
