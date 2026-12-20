using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AracKiralama.App.Models;

public class Kiralama
{
    [Key]
    public int Id { get; set; }

    public int MusteriId { get; set; }
    public Kullanici? Musteri { get; set; }

    public int AracId { get; set; }
    public Arac? Arac { get; set; }

    public int? IslemYapanPersonelId { get; set; }
    public Kullanici? IslemYapanPersonel { get; set; }

    public DateTime BaslangicTarihi { get; set; }
    public DateTime BitisTarihi { get; set; }

    public int GunSayisi { get; set; }

    /// <summary>
    /// Rezervasyon anında kaydedilen günlük ücret. Sonradan araç ücreti değişse dahi korunur.
    /// </summary>
    public decimal GunlukUcretSnapshot { get; set; }

    public decimal ToplamUcret { get; set; }

    /// <summary>
    /// İade planlanan bitiş tarihinden sonra gerçekleşirse hesaplanan gecikme ücreti.
    /// </summary>
    public decimal GecikmeUcreti { get; set; }

    public KiralamaDurumu Durum { get; set; } = KiralamaDurumu.Beklemede;

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    public DateTime GuncellemeTarihi { get; set; } = DateTime.Now;

    [MaxLength(400)]
    public string? MusteriNotu { get; set; }

    [MaxLength(400)]
    public string? RedIptalNedeni { get; set; }

    // Teslim Bilgileri
    public DateTime? TeslimTarihi { get; set; }
    public int? TeslimKilometresi { get; set; }

    [MaxLength(500)]
    public string? TeslimHasarNotu { get; set; }

    // İade Bilgileri
    public DateTime? IadeTarihi { get; set; }
    public int? IadeKilometresi { get; set; }

    [MaxLength(500)]
    public string? IadeHasarNotu { get; set; }

    public ICollection<KiralamaGecmisi> DurumGecmisi { get; set; } = new List<KiralamaGecmisi>();

    [NotMapped]
    public bool GecikmisMi => Durum == KiralamaDurumu.Kiralandi && BitisTarihi.Date < DateTime.Today;

    [NotMapped]
    public int GecikmeGunSayisi => GecikmisMi ? (DateTime.Today - BitisTarihi.Date).Days : 0;

    [NotMapped]
    public decimal GenelToplamUcret => ToplamUcret + GecikmeUcreti;

    [NotMapped]
    public string DurumGosterim => GecikmisMi
        ? $"Gecikmiş ({GecikmeGunSayisi} gün)"
        : Durum.ToDisplayName();

    [NotMapped]
    public string DurumArkaPlan => Durum.ToBadgeBackground(GecikmisMi);

    [NotMapped]
    public string DurumYaziRengi => Durum.ToBadgeForeground(GecikmisMi);

    [NotMapped]
    public string TarihAraligiMetni => $"{BaslangicTarihi:dd.MM.yyyy} - {BitisTarihi:dd.MM.yyyy} ({GunSayisi} gün)";

    [NotMapped]
    public string ToplamUcretMetni => GecikmeUcreti > 0
        ? $"{ToplamUcret:N0} ₺ (+{GecikmeUcreti:N0} ₺ gecikme)"
        : $"{ToplamUcret:N0} ₺";

    [NotMapped]
    public bool MusteriIptalEdebilirMi => Durum == KiralamaDurumu.Beklemede;

    [NotMapped]
    public bool PersonelOnaylayabilirMi => Durum == KiralamaDurumu.Beklemede;

    [NotMapped]
    public bool PersonelReddedebilirMi => Durum == KiralamaDurumu.Beklemede;

    [NotMapped]
    public bool PersonelTeslimEdebilirMi => Durum == KiralamaDurumu.Onaylandi;

    [NotMapped]
    public bool PersonelIadeAlabilirMi => Durum == KiralamaDurumu.Kiralandi;

    // Adım ilerleme durumu (Nielsen: Sistem Durumunun Görünürlüğü)
    [NotMapped]
    public bool Adim1Tamam => true;

    [NotMapped]
    public bool Adim2Tamam => Durum is KiralamaDurumu.Onaylandi or KiralamaDurumu.Kiralandi or KiralamaDurumu.IadeEdildi;

    [NotMapped]
    public bool Adim3Tamam => Durum is KiralamaDurumu.Kiralandi or KiralamaDurumu.IadeEdildi;

    [NotMapped]
    public bool Adim4Tamam => Durum == KiralamaDurumu.IadeEdildi;

    [NotMapped]
    public bool IptalVeyaRed => Durum is KiralamaDurumu.Reddedildi or KiralamaDurumu.IptalEdildi;
}
