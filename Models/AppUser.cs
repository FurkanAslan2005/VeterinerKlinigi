using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class AppUser : IdentityUser
{
    [Required(ErrorMessage = "Ad soyad alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    public string AdSoyad { get; set; } = string.Empty;

    public List<EvcilHayvan> EvcilHayvanlar { get; set; } = new();
    public Veteriner? VeterinerProfili { get; set; }
}
