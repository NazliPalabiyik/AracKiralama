using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AracKiralama.App.Models;

public class Kullanici
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required, MaxLength(160)]
    public string Eposta { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string ParolaHash { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Telefon { get; set; } = string.Empty;

    public KullaniciRolu Rol { get; set; } = KullaniciRolu.Musteri;

    public bool AktifMi { get; set; } = true;

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public ICollection<Kiralama> MusteriKiralamalari { get; set; } = new List<Kiralama>();
    public ICollection<Kiralama> PersonelIslemleri { get; set; } = new List<Kiralama>();

    [NotMapped]
    public string RolAdi => Rol.ToDisplayName();

    [NotMapped]
    public string DurumMetni => AktifMi ? "Aktif" : "Pasif";
}
