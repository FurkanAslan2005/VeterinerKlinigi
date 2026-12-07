using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Hayvan adı en fazla 80 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    public string Irk { get; set; } = string.Empty;

    public DateTime DogumTarihi { get; set; }

    [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
    public double Kilo { get; set; }

    [StringLength(260)]
    public string? FotografYolu { get; set; }

    [Required]
    public string AppUserId { get; set; } = string.Empty;
    public AppUser? Sahip { get; set; }

    public List<AsiKaydi> AsiKayitlari { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}
