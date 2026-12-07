using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Dtos;

public class IslemSonucu<T>
{
    public bool Basarili { get; set; }
    public string Mesaj { get; set; } = string.Empty;
    public T? Veri { get; set; }

    public static IslemSonucu<T> Tamam(T veri, string mesaj = "") =>
        new() { Basarili = true, Veri = veri, Mesaj = mesaj };

    public static IslemSonucu<T> Hata(string mesaj) =>
        new() { Basarili = false, Mesaj = mesaj };
}

public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public string MusaitlikGunleri { get; set; } = string.Empty;
    public string BaslangicSaati { get; set; } = string.Empty;
    public string BitisSaati { get; set; } = string.Empty;
    public List<string> Hizmetler { get; set; } = new();
}

public class UygunSaatlerDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public string Tarih { get; set; } = string.Empty;
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public List<string> UygunSaatler { get; set; } = new();
}

public class AsiKaydiDto
{
    public int Id { get; set; }
    public string AsiAdi { get; set; } = string.Empty;
    public DateTime YapildigiTarih { get; set; }
    public DateTime? SonrakiDozTarihi { get; set; }
    public string? Not { get; set; }
    public int? KalanGun { get; set; }
}

public class HayvanAsiTakvimiDto
{
    public int EvcilHayvanId { get; set; }
    public string HayvanAdi { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string Irk { get; set; } = string.Empty;
    public List<AsiKaydiDto> GecmisAsilar { get; set; } = new();
    public List<AsiKaydiDto> YaklasanAsilar { get; set; } = new();
}

public class HizmetCiroRaporuDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int ToplamRandevuSayisi { get; set; }
    public int BekleyenSayisi { get; set; }
    public int OnaylananSayisi { get; set; }
    public int TamamlananSayisi { get; set; }
    public int ReddedilenSayisi { get; set; }
    public decimal AktifVeTamamlananCiro { get; set; }
    public decimal TamamlananCiro { get; set; }
}

public class RandevuOlusturIstekDto
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Başlangıç tarih ve saati zorunludur.")]
    public DateTime BaslangicTarihSaati { get; set; }
}

public class RandevuSonucDto
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public DateTime BaslangicTarihSaati { get; set; }
    public DateTime BitisTarihSaati { get; set; }
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = string.Empty;
    public string? MuayeneNotu { get; set; }
}
