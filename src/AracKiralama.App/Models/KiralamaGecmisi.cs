using System.ComponentModel.DataAnnotations;

namespace AracKiralama.App.Models;

public class KiralamaGecmisi
{
    [Key]
    public int Id { get; set; }

    public int KiralamaId { get; set; }
    public Kiralama? Kiralama { get; set; }

    public KiralamaDurumu? OncekiDurum { get; set; }
    public KiralamaDurumu YeniDurum { get; set; }

    public int? DegistirenKullaniciId { get; set; }
    public Kullanici? DegistirenKullanici { get; set; }

    public DateTime Tarih { get; set; } = DateTime.Now;

    [MaxLength(400)]
    public string? Aciklama { get; set; }
}
