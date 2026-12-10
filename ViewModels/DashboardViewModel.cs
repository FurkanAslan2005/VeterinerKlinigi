using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

public class DashboardViewModel
{
    public int ToplamKlinik { get; set; }
    public int ToplamHizmet { get; set; }
    public int ToplamVeteriner { get; set; }
    public int ToplamEvcilHayvan { get; set; }
    public int ToplamKullanici { get; set; }

    public int ToplamRandevu { get; set; }
    public int BugunkuRandevu { get; set; }
    public int BekleyenRandevu { get; set; }
    public int OnaylananRandevu { get; set; }
    public int TamamlananRandevu { get; set; }

    public decimal TamamlananCiro { get; set; }
    public decimal AktifVeTamamlananCiro { get; set; }

    public List<Randevu> SonRandevular { get; set; } = new();
    public List<AsiKaydi> YaklasanAsilar { get; set; } = new();
}
