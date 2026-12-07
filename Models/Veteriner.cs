using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150, ErrorMessage = "Uzmanlık alanı en fazla 150 karakter olabilir.")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    // Virgülle ayrılmış gün adları: Pazartesi,Sali,Carsamba,Persembe,Cuma,Cumartesi,Pazar
    [Required(ErrorMessage = "Müsaitlik günleri zorunludur.")]
    [StringLength(200)]
    public string MusaitlikGunleri { get; set; } = "Pazartesi,Sali,Carsamba,Persembe,Cuma";

    public TimeSpan BaslangicSaati { get; set; } = new(9, 0, 0);

    public TimeSpan BitisSaati { get; set; } = new(17, 0, 0);

    public string? AppUserId { get; set; }
    public AppUser? AppUser { get; set; }

    public List<VeterinerHizmet> VeterinerHizmetler { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}
