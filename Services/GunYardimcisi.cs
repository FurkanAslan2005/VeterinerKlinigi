namespace VeterinerKlinigi.Services;

public static class GunYardimcisi
{
    public static readonly (string Anahtar, string Etiket)[] TumGunler =
    {
        ("Pazartesi", "Pazartesi"),
        ("Sali", "Salı"),
        ("Carsamba", "Çarşamba"),
        ("Persembe", "Perşembe"),
        ("Cuma", "Cuma"),
        ("Cumartesi", "Cumartesi"),
        ("Pazar", "Pazar")
    };

    public static string GunAnahtariGetir(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Sali",
        DayOfWeek.Wednesday => "Carsamba",
        DayOfWeek.Thursday => "Persembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => "Pazartesi"
    };

    public static string GunEtiketiGetir(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => "Pazartesi"
    };

    public static string GunleriFormatla(string musaitlikGunleri)
    {
        if (string.IsNullOrWhiteSpace(musaitlikGunleri))
            return "-";

        var harita = TumGunler.ToDictionary(g => g.Anahtar, g => g.Etiket, StringComparer.OrdinalIgnoreCase);
        var parcalar = musaitlikGunleri
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(g => harita.TryGetValue(g, out var etiket) ? etiket : g);

        return string.Join(", ", parcalar);
    }

    public static bool GunMusaitMi(string musaitlikGunleri, DayOfWeek gun)
    {
        if (string.IsNullOrWhiteSpace(musaitlikGunleri))
            return false;

        var aranan = GunAnahtariGetir(gun);
        var liste = musaitlikGunleri.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return liste.Any(g => string.Equals(g, aranan, StringComparison.OrdinalIgnoreCase));
    }
}
