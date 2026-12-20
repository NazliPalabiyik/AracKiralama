using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AracKiralama.App.Models;

public class Arac
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Plaka { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string Marka { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Model { get; set; } = string.Empty;

    public int ModelYili { get; set; }

    [Required, MaxLength(40)]
    public string Kategori { get; set; } = "Sedan";

    [Required, MaxLength(30)]
    public string YakitTuru { get; set; } = "Benzin";

    [Required, MaxLength(30)]
    public string VitesTuru { get; set; } = "Otomatik";

    public int Kilometre { get; set; }

    public decimal GunlukUcret { get; set; }

    [MaxLength(400)]
    public string FotografYolu { get; set; } = "avares://AracKiralama.App/Assets/Cars/sedan.png";

    public AracDurumu Durum { get; set; } = AracDurumu.Musait;

    [MaxLength(500)]
    public string? Aciklama { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public ICollection<Kiralama> Kiralamalar { get; set; } = new List<Kiralama>();

    [NotMapped]
    public string TamAd => $"{Marka} {Model}";

    [NotMapped]
    public string BaslikVeYil => $"{Marka} {Model} ({ModelYili})";

    [NotMapped]
    public string DurumMetni => Durum.ToDisplayName();

    [NotMapped]
    public string DurumArkaPlan => Durum.ToBadgeBackground();

    [NotMapped]
    public string DurumYaziRengi => Durum.ToBadgeForeground();

    [NotMapped]
    public bool KiralanabilirMi => Durum == AracDurumu.Musait;

    [NotMapped]
    public string GunlukUcretMetni => $"{GunlukUcret:N0} ₺ / gün";

    [NotMapped]
    public string KilometreMetni => $"{Kilometre:N0} km";
}
