using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

public class VeterinerViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Veteriner ad soyad bilgisi zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad soyad 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150, ErrorMessage = "Uzmanlık alanı en fazla 150 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Display(Name = "Müsaitlik Günleri")]
    public List<string> SeciliGunler { get; set; } = new() { "Pazartesi", "Sali", "Carsamba", "Persembe", "Cuma" };

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan BaslangicSaati { get; set; } = new(9, 0, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan BitisSaati { get; set; } = new(17, 0, 0);

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetIdleri { get; set; } = new();

    // Yeni veteriner oluştururken giriş hesabı tanımlamak için (opsiyonel)
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-postası (Opsiyonel)")]
    public string? GirisEposta { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Giriş Şifresi (Opsiyonel)")]
    public string? GirisSifre { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BitisSaati <= BaslangicSaati)
        {
            yield return new ValidationResult(
                "Bitiş saati, başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(BitisSaati) });
        }

        if (SeciliGunler == null || !SeciliGunler.Any())
        {
            yield return new ValidationResult(
                "En az bir çalışma günü seçmelisiniz.",
                new[] { nameof(SeciliGunler) });
        }

        if (SeciliHizmetIdleri == null || !SeciliHizmetIdleri.Any())
        {
            yield return new ValidationResult(
                "Veterinerin verebildiği en az bir hizmet seçmelisiniz.",
                new[] { nameof(SeciliHizmetIdleri) });
        }

        if (!string.IsNullOrWhiteSpace(GirisEposta) && string.IsNullOrWhiteSpace(GirisSifre) && Id == 0)
        {
            yield return new ValidationResult(
                "Giriş e-postası girildiğinde şifre alanı da doldurulmalıdır.",
                new[] { nameof(GirisSifre) });
        }
    }
}
