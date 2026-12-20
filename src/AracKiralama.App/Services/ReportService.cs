using AracKiralama.App.Data;
using AracKiralama.App.Models;
using Microsoft.EntityFrameworkCore;

namespace AracKiralama.App.Services;

public class AracIstatistikItem
{
    public string Plaka { get; set; } = string.Empty;
    public string AracAdi { get; set; } = string.Empty;
    public string Kategori { get; set; } = string.Empty;
    public int KiralamaSayisi { get; set; }
    public decimal ToplamGelir { get; set; }
    public double YuzdeGenislik { get; set; }
    public string GelirMetni => $"{ToplamGelir:N0} ₺";
}

public class KategoriIstatistikItem
{
    public string Kategori { get; set; } = string.Empty;
    public int KiralamaSayisi { get; set; }
    public decimal ToplamGelir { get; set; }
    public double YuzdeGenislik { get; set; }
    public string GelirMetni => $"{ToplamGelir:N0} ₺";
}

public class RaporOzeti
{
    public RaporDonemi Donem { get; set; }
    public int ToplamTalepSayisi { get; set; }
    public int TamamlananKiralamaSayisi { get; set; }
    public int AktifKiralamaSayisi { get; set; }
    public int BekleyenTalepSayisi { get; set; }
    public int IptalRedSayisi { get; set; }
    public int GecikmisIadeSayisi { get; set; }
    public decimal TamamlananToplamGelir { get; set; }
    public decimal ToplamGecikmeGeliri { get; set; }
    public int ToplamFiloSayisi { get; set; }
    public int MusaitAracSayisi { get; set; }
    public int BakimdaAracSayisi { get; set; }
    public List<AracIstatistikItem> EnCokKiralananAraclar { get; set; } = [];
    public List<KategoriIstatistikItem> EnCokKiralananKategoriler { get; set; } = [];
    public List<Kiralama> GecikmisIadeler { get; set; } = [];

    public string ToplamGelirMetni => $"{TamamlananToplamGelir:N0} ₺";
}

public class ReportService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public ReportService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    public async Task<RaporOzeti> RaporOlusturAsync(RaporDonemi donem, DateTime? bugun = null)
    {
        var referansBugun = (bugun ?? DateTime.Today).Date;
        DateTime? baslangicSiniri = donem switch
        {
            RaporDonemi.Gunluk => referansBugun,
            RaporDonemi.Haftalik => referansBugun.AddDays(-6),
            RaporDonemi.Aylik => referansBugun.AddDays(-29),
            _ => null
        };

        await using var db = new AppDbContext(_dbOptions);

        var araclar = await db.Araclar.AsNoTracking().ToListAsync();
        var tumKiralamalar = await db.Kiralamalar
            .AsNoTracking()
            .Include(k => k.Arac)
            .Include(k => k.Musteri)
            .ToListAsync();

        var donemKiralamalari = baslangicSiniri.HasValue
            ? tumKiralamalar.Where(k =>
                k.OlusturmaTarihi.Date >= baslangicSiniri.Value ||
                (k.IadeTarihi.HasValue && k.IadeTarihi.Value.Date >= baslangicSiniri.Value) ||
                (k.TeslimTarihi.HasValue && k.TeslimTarihi.Value.Date >= baslangicSiniri.Value)).ToList()
            : tumKiralamalar;

        var tamamlananlar = donemKiralamalari
            .Where(k => k.Durum == KiralamaDurumu.IadeEdildi &&
                        (!baslangicSiniri.HasValue || (k.IadeTarihi ?? k.GuncellemeTarihi).Date >= baslangicSiniri.Value))
            .ToList();

        var gecikmisler = tumKiralamalar
            .Where(k => k.Durum == KiralamaDurumu.Kiralandi && k.BitisTarihi.Date < referansBugun)
            .OrderBy(k => k.BitisTarihi)
            .ToList();

        var gecerliKiralamalar = donemKiralamalari
            .Where(k => k.Durum is KiralamaDurumu.Onaylandi or KiralamaDurumu.Kiralandi or KiralamaDurumu.IadeEdildi)
            .ToList();

        var enCokAraclar = gecerliKiralamalar
            .Where(k => k.Arac is not null)
            .GroupBy(k => k.AracId)
            .Select(g =>
            {
                var arac = g.First().Arac!;
                return new AracIstatistikItem
                {
                    Plaka = arac.Plaka,
                    AracAdi = $"{arac.Marka} {arac.Model}",
                    Kategori = arac.Kategori,
                    KiralamaSayisi = g.Count(),
                    ToplamGelir = g.Where(x => x.Durum == KiralamaDurumu.IadeEdildi).Sum(x => x.GenelToplamUcret)
                };
            })
            .OrderByDescending(x => x.KiralamaSayisi)
            .ThenByDescending(x => x.ToplamGelir)
            .Take(8)
            .ToList();

        var maxAracSayisi = enCokAraclar.Count > 0 ? enCokAraclar.Max(x => x.KiralamaSayisi) : 1;
        foreach (var item in enCokAraclar)
            item.YuzdeGenislik = Math.Max(18, (double)item.KiralamaSayisi / maxAracSayisi * 220.0);

        var enCokKategoriler = gecerliKiralamalar
            .Where(k => k.Arac is not null)
            .GroupBy(k => k.Arac!.Kategori)
            .Select(g => new KategoriIstatistikItem
            {
                Kategori = g.Key,
                KiralamaSayisi = g.Count(),
                ToplamGelir = g.Where(x => x.Durum == KiralamaDurumu.IadeEdildi).Sum(x => x.GenelToplamUcret)
            })
            .OrderByDescending(x => x.KiralamaSayisi)
            .ThenByDescending(x => x.ToplamGelir)
            .ToList();

        var maxKatSayisi = enCokKategoriler.Count > 0 ? enCokKategoriler.Max(x => x.KiralamaSayisi) : 1;
        foreach (var item in enCokKategoriler)
            item.YuzdeGenislik = Math.Max(18, (double)item.KiralamaSayisi / maxKatSayisi * 220.0);

        return new RaporOzeti
        {
            Donem = donem,
            ToplamTalepSayisi = donemKiralamalari.Count,
            TamamlananKiralamaSayisi = tamamlananlar.Count,
            AktifKiralamaSayisi = tumKiralamalar.Count(k => k.Durum == KiralamaDurumu.Kiralandi),
            BekleyenTalepSayisi = tumKiralamalar.Count(k => k.Durum == KiralamaDurumu.Beklemede),
            IptalRedSayisi = donemKiralamalari.Count(k => k.Durum is KiralamaDurumu.IptalEdildi or KiralamaDurumu.Reddedildi),
            GecikmisIadeSayisi = gecikmisler.Count,
            TamamlananToplamGelir = tamamlananlar.Sum(k => k.GenelToplamUcret),
            ToplamGecikmeGeliri = tamamlananlar.Sum(k => k.GecikmeUcreti),
            ToplamFiloSayisi = araclar.Count,
            MusaitAracSayisi = araclar.Count(a => a.Durum == AracDurumu.Musait),
            BakimdaAracSayisi = araclar.Count(a => a.Durum == AracDurumu.Bakimda),
            EnCokKiralananAraclar = enCokAraclar,
            EnCokKiralananKategoriler = enCokKategoriler,
            GecikmisIadeler = gecikmisler
        };
    }
}
