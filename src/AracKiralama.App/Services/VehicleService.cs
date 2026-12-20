using AracKiralama.App.Data;
using AracKiralama.App.Models;
using Microsoft.EntityFrameworkCore;

namespace AracKiralama.App.Services;

public class AracFiltre
{
    public string? AramaMetni { get; set; }
    public string? Marka { get; set; }
    public string? Model { get; set; }
    public string? Kategori { get; set; }
    public string? YakitTuru { get; set; }
    public string? VitesTuru { get; set; }
    public decimal? MinUcret { get; set; }
    public decimal? MaxUcret { get; set; }
    public bool SadeceMusait { get; set; }
    public bool PasifleriGizle { get; set; }
}

public class VehicleService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public static readonly string[] Kategoriler = ["Ekonomi", "Sedan", "Hatchback", "SUV", "Lüks", "Ticari"];
    public static readonly string[] YakitTurleri = ["Benzin", "Dizel", "Hibrit", "Elektrik"];
    public static readonly string[] VitesTurleri = ["Otomatik", "Manuel"];

    public static readonly (string Etiket, string Yol)[] HazirFotograflar =
    [
        ("Sedan", "avares://AracKiralama.App/Assets/Cars/sedan.png"),
        ("Hatchback", "avares://AracKiralama.App/Assets/Cars/hatchback.png"),
        ("SUV", "avares://AracKiralama.App/Assets/Cars/suv.png"),
        ("Elektrikli SUV", "avares://AracKiralama.App/Assets/Cars/electric.png"),
        ("Lüks Sedan", "avares://AracKiralama.App/Assets/Cars/luxury.png"),
        ("Ticari", "avares://AracKiralama.App/Assets/Cars/van.png")
    ];

    public VehicleService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    public async Task<List<Arac>> ListeleAsync(AracFiltre? filtre = null)
    {
        await using var db = new AppDbContext(_dbOptions);
        var query = db.Araclar.AsNoTracking().AsQueryable();

        if (filtre is not null)
        {
            if (filtre.PasifleriGizle)
                query = query.Where(a => a.Durum != AracDurumu.Pasif);

            if (filtre.SadeceMusait)
                query = query.Where(a => a.Durum == AracDurumu.Musait);

            if (!string.IsNullOrWhiteSpace(filtre.Marka) && filtre.Marka != "Tümü")
                query = query.Where(a => a.Marka == filtre.Marka);

            if (!string.IsNullOrWhiteSpace(filtre.Model) && filtre.Model != "Tümü")
                query = query.Where(a => a.Model == filtre.Model);

            if (!string.IsNullOrWhiteSpace(filtre.Kategori) && filtre.Kategori != "Tümü")
                query = query.Where(a => a.Kategori == filtre.Kategori);

            if (!string.IsNullOrWhiteSpace(filtre.YakitTuru) && filtre.YakitTuru != "Tümü")
                query = query.Where(a => a.YakitTuru == filtre.YakitTuru);

            if (!string.IsNullOrWhiteSpace(filtre.VitesTuru) && filtre.VitesTuru != "Tümü")
                query = query.Where(a => a.VitesTuru == filtre.VitesTuru);
        }

        var liste = await query.OrderBy(a => a.Marka).ThenBy(a => a.Model).ToListAsync();

        if (filtre is not null)
        {
            if (filtre.MinUcret.HasValue)
                liste = liste.Where(a => a.GunlukUcret >= filtre.MinUcret.Value).ToList();

            if (filtre.MaxUcret.HasValue)
                liste = liste.Where(a => a.GunlukUcret <= filtre.MaxUcret.Value).ToList();

            if (!string.IsNullOrWhiteSpace(filtre.AramaMetni))
            {
                var q = filtre.AramaMetni.Trim().ToLowerInvariant();
                liste = liste.Where(a =>
                    a.Marka.ToLowerInvariant().Contains(q) ||
                    a.Model.ToLowerInvariant().Contains(q) ||
                    a.Plaka.ToLowerInvariant().Contains(q) ||
                    a.Kategori.ToLowerInvariant().Contains(q) ||
                    a.YakitTuru.ToLowerInvariant().Contains(q) ||
                    a.VitesTuru.ToLowerInvariant().Contains(q)).ToList();
            }
        }

        return liste;
    }

    public async Task<Arac?> GetirAsync(int aracId)
    {
        await using var db = new AppDbContext(_dbOptions);
        return await db.Araclar.AsNoTracking().FirstOrDefaultAsync(a => a.Id == aracId);
    }

    public async Task<ServiceResult<Arac>> EkleAsync(Arac arac, Kullanici? islemYapan = null)
    {
        if (islemYapan is not null && islemYapan.Rol != KullaniciRolu.Yonetici)
            return ServiceResult<Arac>.Hata("Bu işlem için yönetici yetkisi gereklidir.");

        var dogrulama = ValidationService.AracDogrula(
            arac.Plaka, arac.Marka, arac.Model, arac.ModelYili,
            arac.Kategori, arac.YakitTuru, arac.VitesTuru,
            arac.Kilometre, arac.GunlukUcret);

        if (!dogrulama.Basarili)
            return ServiceResult<Arac>.Hata(dogrulama.Mesaj);

        var plaka = ValidationService.PlakaNormalizeEt(arac.Plaka);

        await using var db = new AppDbContext(_dbOptions);
        if (await db.Araclar.AnyAsync(a => a.Plaka == plaka))
            return ServiceResult<Arac>.Hata("Bu plaka zaten sistemde kayıtlıdır.");

        arac.Plaka = plaka;
        arac.Marka = arac.Marka.Trim();
        arac.Model = arac.Model.Trim();
        arac.Aciklama = arac.Aciklama?.Trim();
        if (string.IsNullOrWhiteSpace(arac.FotografYolu))
            arac.FotografYolu = "avares://AracKiralama.App/Assets/Cars/sedan.png";
        arac.OlusturmaTarihi = DateTime.Now;

        db.Araclar.Add(arac);
        await db.SaveChangesAsync();

        return ServiceResult<Arac>.Ok(arac, $"{arac.Plaka} plakalı araç filoya eklendi.");
    }

    public async Task<ServiceResult<Arac>> GuncelleAsync(Arac guncelArac, Kullanici? islemYapan = null)
    {
        if (islemYapan is not null && islemYapan.Rol != KullaniciRolu.Yonetici)
            return ServiceResult<Arac>.Hata("Bu işlem için yönetici yetkisi gereklidir.");

        var dogrulama = ValidationService.AracDogrula(
            guncelArac.Plaka, guncelArac.Marka, guncelArac.Model, guncelArac.ModelYili,
            guncelArac.Kategori, guncelArac.YakitTuru, guncelArac.VitesTuru,
            guncelArac.Kilometre, guncelArac.GunlukUcret);

        if (!dogrulama.Basarili)
            return ServiceResult<Arac>.Hata(dogrulama.Mesaj);

        var plaka = ValidationService.PlakaNormalizeEt(guncelArac.Plaka);

        await using var db = new AppDbContext(_dbOptions);
        var mevcut = await db.Araclar.FirstOrDefaultAsync(a => a.Id == guncelArac.Id);
        if (mevcut is null)
            return ServiceResult<Arac>.Hata("Güncellenecek araç bulunamadı.");

        if (await db.Araclar.AnyAsync(a => a.Plaka == plaka && a.Id != guncelArac.Id))
            return ServiceResult<Arac>.Hata("Bu plaka başka bir araca kayıtlıdır.");

        mevcut.Plaka = plaka;
        mevcut.Marka = guncelArac.Marka.Trim();
        mevcut.Model = guncelArac.Model.Trim();
        mevcut.ModelYili = guncelArac.ModelYili;
        mevcut.Kategori = guncelArac.Kategori;
        mevcut.YakitTuru = guncelArac.YakitTuru;
        mevcut.VitesTuru = guncelArac.VitesTuru;
        mevcut.Kilometre = guncelArac.Kilometre;
        mevcut.GunlukUcret = guncelArac.GunlukUcret;
        mevcut.FotografYolu = string.IsNullOrWhiteSpace(guncelArac.FotografYolu)
            ? mevcut.FotografYolu
            : guncelArac.FotografYolu;
        mevcut.Durum = guncelArac.Durum;
        mevcut.Aciklama = guncelArac.Aciklama?.Trim();

        await db.SaveChangesAsync();
        return ServiceResult<Arac>.Ok(mevcut, $"{mevcut.Plaka} plakalı araç güncellendi.");
    }

    public async Task<ServiceResult> DurumDegistirAsync(int aracId, AracDurumu yeniDurum, Kullanici? islemYapan = null)
    {
        if (islemYapan is not null && islemYapan.Rol != KullaniciRolu.Yonetici)
            return ServiceResult.Hata("Bu işlem için yönetici yetkisi gereklidir.");

        await using var db = new AppDbContext(_dbOptions);
        var arac = await db.Araclar.FirstOrDefaultAsync(a => a.Id == aracId);
        if (arac is null)
            return ServiceResult.Hata("Araç bulunamadı.");

        if (yeniDurum != AracDurumu.Musait)
        {
            var aktifKiradaMi = await db.Kiralamalar.AnyAsync(k =>
                k.AracId == aracId && k.Durum == KiralamaDurumu.Kiralandi);

            if (aktifKiradaMi)
                return ServiceResult.Hata("Şu anda müşteride kirada olan aracın durumu değiştirilemez.");
        }

        arac.Durum = yeniDurum;
        await db.SaveChangesAsync();
        return ServiceResult.Ok($"{arac.Plaka} aracının durumu '{yeniDurum.ToDisplayName()}' olarak güncellendi.");
    }

    public async Task<ServiceResult> SilAsync(int aracId, Kullanici? islemYapan = null)
    {
        if (islemYapan is not null && islemYapan.Rol != KullaniciRolu.Yonetici)
            return ServiceResult.Hata("Bu işlem için yönetici yetkisi gereklidir.");

        await using var db = new AppDbContext(_dbOptions);
        var arac = await db.Araclar.FirstOrDefaultAsync(a => a.Id == aracId);
        if (arac is null)
            return ServiceResult.Hata("Araç bulunamadı.");

        var kiralamaVarMi = await db.Kiralamalar.AnyAsync(k => k.AracId == aracId);
        if (kiralamaVarMi)
        {
            var aktifKiradaMi = await db.Kiralamalar.AnyAsync(k =>
                k.AracId == aracId && (k.Durum == KiralamaDurumu.Kiralandi || k.Durum == KiralamaDurumu.Onaylandi));

            if (aktifKiradaMi)
                return ServiceResult.Hata("Aktif veya onaylanmış kiralaması bulunan araç silinemez.");

            arac.Durum = AracDurumu.Pasif;
            await db.SaveChangesAsync();
            return ServiceResult.Ok(
                $"{arac.Plaka} geçmiş kiralama kayıtlarına sahip olduğu için silinmek yerine 'Pasif' durumuna alındı.");
        }

        db.Araclar.Remove(arac);
        await db.SaveChangesAsync();
        return ServiceResult.Ok($"{arac.Plaka} plakalı araç filodan kalıcı olarak silindi.");
    }
}
