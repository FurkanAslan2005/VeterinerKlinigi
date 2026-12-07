using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

public class RandevuOlusturViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1);

    [Required(ErrorMessage = "Randevu saati zorunludur.")]
    [Display(Name = "Randevu Saati")]
    public string Saat { get; set; } = "10:00";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!TimeSpan.TryParse(Saat, out var saatDegeri))
        {
            yield return new ValidationResult("Geçerli bir saat formatı seçiniz (Örn: 10:30).", new[] { nameof(Saat) });
            yield break;
        }

        var tamTarih = Tarih.Date.Add(saatDegeri);
        if (tamTarih <= DateTime.Now)
        {
            yield return new ValidationResult("Geçmiş bir tarih veya saat için randevu alınamaz.", new[] { nameof(Tarih) });
        }
    }
}

public class RandevuDurumGuncelleViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Durum seçimi zorunludur.")]
    [Display(Name = "Randevu Durumu")]
    public RandevuDurumu Durum { get; set; }

    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }
}
