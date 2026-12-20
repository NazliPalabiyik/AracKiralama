using AracKiralama.App.Data;
using AracKiralama.App.Models;
using Microsoft.EntityFrameworkCore;

namespace AracKiralama.App.Services;

public class GunlukIslemOzeti
{
    public List<Kiralama> BugunTeslimEdilenler { get; set; } = [];
    public List<Kiralama> BugunIadeEdilenler { get; set; } = [];
    public List<Kiralama> TeslimiBeklenenler { get; set; } = [];
    public List<Kiralama> IadesiGecikenler { get; set; } = [];
}

public class RentalService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public RentalService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    /// <summary>
    /// Aracın belirli tarih aralığında (bitiş günü hariç) müsait olup olmadığını kontrol eder.
    /// Bakımda veya pasif olan, onaylanmış/aktif kiralamayla çakışan ya da gecikmiş aktif kiralaması
    /// bulunan araçlar müsait değildir.
    /// </summary>
    public async Task<bool> AracMusaitMiAsync(
        int aracId,
        DateTime baslangic,
        DateTime bitis,
        int? haricKiralamaId = null,
        DateTime? bugun = null)
    {
        await using var db = new AppDbContext(_dbOptions);
        return await AracMusaitMiInternalAsync(db, aracId, baslangic, bitis, haricKiralamaId, bugun ?? DateTime.Today);
    }

    private static async Task<bool> AracMusaitMiInternalAsync(
        AppDbContext db,
        int aracId,
        DateTime baslangic,
        DateTime bitis,
        int? haricKiralamaId,
        DateTime referansBugun)
    {
        var arac = await db.Araclar.AsNoTracking().FirstOrDefaultAsync(a => a.Id == aracId);
        if (arac is null || arac.Durum != AracDurumu.Musait)
            return false;

        var start = baslangic.Date;
        var end = bitis.Date;

        var aktifKiralamalar = await db.Kiralamalar
            .AsNoTracking()
            .Where(k =>
                k.AracId == aracId &&
                (k.Durum == KiralamaDurumu.Onaylandi || k.Durum == KiralamaDurumu.Kiralandi) &&
                (!haricKiralamaId.HasValue || k.Id != haricKiralamaId.Value))
            .ToListAsync();

        // Gecikmiş aktif kiralama varsa araç teslim alınmadığı için müsait değildir
        if (aktifKiralamalar.Any(k => k.Durum == KiralamaDurumu.Kiralandi && k.BitisTarihi.Date < referansBugun.Date))
            return false;

        // Yarı-açık aralık [Baslangic, Bitis) çakışma kontrolü (bitiş günü hariç)
        var cakismaVar = aktifKiralamalar.Any(k =>
            k.BaslangicTarihi.Date < end && start < k.BitisTarihi.Date);

        return !cakismaVar;
    }

    public async Task<ServiceResult<Kiralama>> TalepOlusturAsync(
        int musteriId,
        int aracId,
        DateTime baslangic,
        DateTime bitis,
        string? musteriNotu = null,
        DateTime? bugun = null)
    {
        var referansBugun = (bugun ?? DateTime.Today).Date;
        var tarihKontrol = ValidationService.KiralamaTarihDogrula(baslangic, bitis, referansBugun);
        if (!tarihKontrol.Basarili)
            return ServiceResult<Kiralama>.Hata(tarihKontrol.Mesaj);

        await using var db = new AppDbContext(_dbOptions);

        var musteri = await db.Kullanicilar.FirstOrDefaultAsync(u => u.Id == musteriId && u.AktifMi);
        if (musteri is null)
            return ServiceResult<Kiralama>.Hata("Geçerli müşteri hesabı bulunamadı.");

        var arac = await db.Araclar.FirstOrDefaultAsync(a => a.Id == aracId);
        if (arac is null)
            return ServiceResult<Kiralama>.Hata("Seçilen araç bulunamadı.");

        var musaitMi = await AracMusaitMiInternalAsync(db, aracId, baslangic, bitis, null, referansBugun);
        if (!musaitMi)
            return ServiceResult<Kiralama>.Hata(ValidationService.AracMusaitDegilMesaji);

        var (gunSayisi, toplamUcret) = ValidationService.UcretHesapla(baslangic, bitis, arac.GunlukUcret);

        var kiralama = new Kiralama
        {
            MusteriId = musteriId,
            AracId = aracId,
            BaslangicTarihi = baslangic.Date,
            BitisTarihi = bitis.Date,
            GunSayisi = gunSayisi,
            GunlukUcretSnapshot = arac.GunlukUcret,
            ToplamUcret = toplamUcret,
            GecikmeUcreti = 0m,
            Durum = KiralamaDurumu.Beklemede,
            OlusturmaTarihi = DateTime.Now,
            GuncellemeTarihi = DateTime.Now,
            MusteriNotu = string.IsNullOrWhiteSpace(musteriNotu) ? null : musteriNotu.Trim()
        };

        db.Kiralamalar.Add(kiralama);
        await db.SaveChangesAsync();

        db.KiralamaGecmisleri.Add(new KiralamaGecmisi
        {
            KiralamaId = kiralama.Id,
            OncekiDurum = null,
            YeniDurum = KiralamaDurumu.Beklemede,
            DegistirenKullaniciId = musteriId,
            Tarih = DateTime.Now,
            Aciklama = "Müşteri tarafından kiralama talebi oluşturuldu."
        });
        await db.SaveChangesAsync();

        return ServiceResult<Kiralama>.Ok(
            kiralama,
            $"Kiralama talebiniz oluşturuldu (#{kiralama.Id}). Toplam ücret: {toplamUcret:N0} ₺ ({gunSayisi} gün).");
    }

    public async Task<ServiceResult> MusteriIptalEtAsync(int kiralamaId, int musteriId, string? iptalNedeni = null)
    {
        await using var db = new AppDbContext(_dbOptions);
        var kiralama = await db.Kiralamalar.FirstOrDefaultAsync(k => k.Id == kiralamaId);
        if (kiralama is null)
            return ServiceResult.Hata("Kiralama kaydı bulunamadı.");

        if (kiralama.MusteriId != musteriId)
            return ServiceResult.Hata("Sadece kendi kiralama taleplerinizi iptal edebilirsiniz.");

        if (kiralama.Durum != KiralamaDurumu.Beklemede)
            return ServiceResult.Hata("Yalnızca 'Beklemede' durumundaki talepler iptal edilebilir.");

        var onceki = kiralama.Durum;
        kiralama.Durum = KiralamaDurumu.IptalEdildi;
        kiralama.RedIptalNedeni = string.IsNullOrWhiteSpace(iptalNedeni)
            ? "Müşteri tarafından iptal edildi."
            : iptalNedeni.Trim();
        kiralama.GuncellemeTarihi = DateTime.Now;

        db.KiralamaGecmisleri.Add(new KiralamaGecmisi
        {
            KiralamaId = kiralama.Id,
            OncekiDurum = onceki,
            YeniDurum = KiralamaDurumu.IptalEdildi,
            DegistirenKullaniciId = musteriId,
            Tarih = DateTime.Now,
            Aciklama = kiralama.RedIptalNedeni
        });

        await db.SaveChangesAsync();
        return ServiceResult.Ok($"#{kiralama.Id} numaralı kiralama talebi iptal edildi.");
    }

    public async Task<ServiceResult> OnaylaAsync(int kiralamaId, Kullanici personel, DateTime? bugun = null)
    {
        if (personel.Rol is not (KullaniciRolu.Personel or KullaniciRolu.Yonetici))
            return ServiceResult.Hata("Bu işlem için personel veya yönetici yetkisi gereklidir.");

        await using var db = new AppDbContext(_dbOptions);
        var kiralama = await db.Kiralamalar.Include(k => k.Arac).FirstOrDefaultAsync(k => k.Id == kiralamaId);
        if (kiralama is null)
            return ServiceResult.Hata("Kiralama talebi bulunamadı.");

        if (kiralama.Durum != KiralamaDurumu.Beklemede)
            return ServiceResult.Hata("Geçersiz durum geçişi: Yalnızca 'Beklemede' olan talepler onaylanabilir.");

        // Onay sırasında müsaitlik yeniden kontrol edilir (PDF Değerlendirme Kriteri #5)
        var referansBugun = (bugun ?? DateTime.Today).Date;
        var musaitMi = await AracMusaitMiInternalAsync(
            db, kiralama.AracId, kiralama.BaslangicTarihi, kiralama.BitisTarihi, kiralama.Id, referansBugun);

        if (!musaitMi)
            return ServiceResult.Hata(ValidationService.AracMusaitDegilMesaji);

        var onceki = kiralama.Durum;
        kiralama.Durum = KiralamaDurumu.Onaylandi;
        kiralama.IslemYapanPersonelId = personel.Id;
        kiralama.GuncellemeTarihi = DateTime.Now;

        db.KiralamaGecmisleri.Add(new KiralamaGecmisi
        {
            KiralamaId = kiralama.Id,
            OncekiDurum = onceki,
            YeniDurum = KiralamaDurumu.Onaylandi,
            DegistirenKullaniciId = personel.Id,
            Tarih = DateTime.Now,
            Aciklama = $"{personel.AdSoyad} tarafından onaylandı."
        });

        await db.SaveChangesAsync();
        return ServiceResult.Ok($"#{kiralama.Id} numaralı talep onaylandı.");
    }

    public async Task<ServiceResult> ReddetAsync(int kiralamaId, Kullanici personel, string? redNedeni = null)
    {
        if (personel.Rol is not (KullaniciRolu.Personel or KullaniciRolu.Yonetici))
            return ServiceResult.Hata("Bu işlem için personel veya yönetici yetkisi gereklidir.");

        await using var db = new AppDbContext(_dbOptions);
        var kiralama = await db.Kiralamalar.FirstOrDefaultAsync(k => k.Id == kiralamaId);
        if (kiralama is null)
            return ServiceResult.Hata("Kiralama talebi bulunamadı.");

        if (kiralama.Durum != KiralamaDurumu.Beklemede)
            return ServiceResult.Hata("Geçersiz durum geçişi: Yalnızca 'Beklemede' olan talepler reddedilebilir.");

        var onceki = kiralama.Durum;
        kiralama.Durum = KiralamaDurumu.Reddedildi;
        kiralama.IslemYapanPersonelId = personel.Id;
        kiralama.RedIptalNedeni = string.IsNullOrWhiteSpace(redNedeni)
            ? "Personel tarafından reddedildi."
            : redNedeni.Trim();
        kiralama.GuncellemeTarihi = DateTime.Now;

        db.KiralamaGecmisleri.Add(new KiralamaGecmisi
        {
            KiralamaId = kiralama.Id,
            OncekiDurum = onceki,
            YeniDurum = KiralamaDurumu.Reddedildi,
            DegistirenKullaniciId = personel.Id,
            Tarih = DateTime.Now,
            Aciklama = kiralama.RedIptalNedeni
        });

        await db.SaveChangesAsync();
        return ServiceResult.Ok($"#{kiralama.Id} numaralı talep reddedildi.");
    }

    public async Task<ServiceResult> TeslimEtAsync(
        int kiralamaId,
        Kullanici personel,
        int teslimKilometresi,
        string? hasarNotu,
        DateTime? teslimTarihi = null)
    {
        if (personel.Rol is not (KullaniciRolu.Personel or KullaniciRolu.Yonetici))
            return ServiceResult.Hata("Bu işlem için personel veya yönetici yetkisi gereklidir.");

        if (teslimKilometresi < 0)
            return ServiceResult.Hata("Teslim kilometresi negatif olamaz.");

        await using var db = new AppDbContext(_dbOptions);
        var kiralama = await db.Kiralamalar.Include(k => k.Arac).FirstOrDefaultAsync(k => k.Id == kiralamaId);
        if (kiralama is null || kiralama.Arac is null)
            return ServiceResult.Hata("Kiralama kaydı bulunamadı.");

        if (kiralama.Durum != KiralamaDurumu.Onaylandi)
            return ServiceResult.Hata("Geçersiz durum geçişi: Yalnızca 'Onaylandı' durumundaki talepler teslim edilebilir.");

        if (kiralama.Arac.Durum != AracDurumu.Musait)
            return ServiceResult.Hata("Bakımda veya pasif durumdaki araç teslim edilemez.");

        // Araç başka bir aktif kiralamadaysa (veya gecikmiş durumdaysa) yeniden teslim edilemez!
        var baskaAktifVar = await db.Kiralamalar.AnyAsync(k =>
            k.AracId == kiralama.AracId &&
            k.Id != kiralama.Id &&
            k.Durum == KiralamaDurumu.Kiralandi);

        if (baskaAktifVar)
            return ServiceResult.Hata("Bu araç henüz önceki kiralamadan iade alınmadığı (veya gecikmiş olduğu) için teslim edilemez.");

        if (teslimKilometresi < kiralama.Arac.Kilometre)
            return ServiceResult.Hata($"Teslim kilometresi aracın mevcut kilometresinden ({kiralama.Arac.Kilometre:N0} km) düşük olamaz.");

        var onceki = kiralama.Durum;
        var gercekTeslimTarihi = teslimTarihi ?? DateTime.Now;

        kiralama.Durum = KiralamaDurumu.Kiralandi;
        kiralama.IslemYapanPersonelId = personel.Id;
        kiralama.TeslimTarihi = gercekTeslimTarihi;
        kiralama.TeslimKilometresi = teslimKilometresi;
        kiralama.TeslimHasarNotu = string.IsNullOrWhiteSpace(hasarNotu) ? "Hasar tespit edilmedi." : hasarNotu.Trim();
        kiralama.Arac.Kilometre = teslimKilometresi;
        kiralama.GuncellemeTarihi = DateTime.Now;

        db.KiralamaGecmisleri.Add(new KiralamaGecmisi
        {
            KiralamaId = kiralama.Id,
            OncekiDurum = onceki,
            YeniDurum = KiralamaDurumu.Kiralandi,
            DegistirenKullaniciId = personel.Id,
            Tarih = DateTime.Now,
            Aciklama = $"Araç {teslimKilometresi:N0} km ile teslim edildi. Not: {kiralama.TeslimHasarNotu}"
        });

        await db.SaveChangesAsync();
        return ServiceResult.Ok($"#{kiralama.Id} numaralı kiralama için araç teslim edildi.");
    }

    public async Task<ServiceResult> IadeAlAsync(
        int kiralamaId,
        Kullanici personel,
        int iadeKilometresi,
        string? hasarNotu,
        DateTime? iadeTarihi = null)
    {
        if (personel.Rol is not (KullaniciRolu.Personel or KullaniciRolu.Yonetici))
            return ServiceResult.Hata("Bu işlem için personel veya yönetici yetkisi gereklidir.");

        await using var db = new AppDbContext(_dbOptions);
        var kiralama = await db.Kiralamalar.Include(k => k.Arac).FirstOrDefaultAsync(k => k.Id == kiralamaId);
        if (kiralama is null || kiralama.Arac is null)
            return ServiceResult.Hata("Kiralama kaydı bulunamadı.");

        if (kiralama.Durum != KiralamaDurumu.Kiralandi)
            return ServiceResult.Hata("Geçersiz durum geçişi: Yalnızca 'Kiralandı' durumundaki araçlar iade alınabilir.");

        var minKm = kiralama.TeslimKilometresi ?? kiralama.Arac.Kilometre;
        if (iadeKilometresi < minKm)
            return ServiceResult.Hata($"İade kilometresi teslim kilometresinden ({minKm:N0} km) düşük olamaz.");

        var gercekIadeTarihi = iadeTarihi ?? DateTime.Now;
        if (kiralama.TeslimTarihi.HasValue && gercekIadeTarihi.Date < kiralama.TeslimTarihi.Value.Date)
            return ServiceResult.Hata("İade tarihi teslim tarihinden önce olamaz.");

        var gecikmeGun = Math.Max(0, (gercekIadeTarihi.Date - kiralama.BitisTarihi.Date).Days);
        var gecikmeUcreti = gecikmeGun * kiralama.GunlukUcretSnapshot;

        var onceki = kiralama.Durum;
        kiralama.Durum = KiralamaDurumu.IadeEdildi;
        kiralama.IslemYapanPersonelId = personel.Id;
        kiralama.IadeTarihi = gercekIadeTarihi;
        kiralama.IadeKilometresi = iadeKilometresi;
        kiralama.IadeHasarNotu = string.IsNullOrWhiteSpace(hasarNotu) ? "Hasarsız iade alındı." : hasarNotu.Trim();
        kiralama.GecikmeUcreti = gecikmeUcreti;
        kiralama.Arac.Kilometre = iadeKilometresi;
        kiralama.GuncellemeTarihi = DateTime.Now;

        db.KiralamaGecmisleri.Add(new KiralamaGecmisi
        {
            KiralamaId = kiralama.Id,
            OncekiDurum = onceki,
            YeniDurum = KiralamaDurumu.IadeEdildi,
            DegistirenKullaniciId = personel.Id,
            Tarih = DateTime.Now,
            Aciklama = gecikmeGun > 0
                ? $"Araç {iadeKilometresi:N0} km ile iade alındı ({gecikmeGun} gün gecikme, +{gecikmeUcreti:N0} ₺). Not: {kiralama.IadeHasarNotu}"
                : $"Araç {iadeKilometresi:N0} km ile iade alındı. Not: {kiralama.IadeHasarNotu}"
        });

        await db.SaveChangesAsync();

        var ekBilgi = gecikmeGun > 0 ? $" ({gecikmeGun} gün gecikme ücreti: {gecikmeUcreti:N0} ₺)" : string.Empty;
        return ServiceResult.Ok($"#{kiralama.Id} numaralı kiralama iade alındı ve kapatıldı.{ekBilgi}");
    }

    public async Task<List<Kiralama>> MusteriKiralamalariniGetirAsync(int musteriId)
    {
        await using var db = new AppDbContext(_dbOptions);
        return await db.Kiralamalar
            .AsNoTracking()
            .Include(k => k.Arac)
            .Include(k => k.IslemYapanPersonel)
            .Where(k => k.MusteriId == musteriId)
            .OrderByDescending(k => k.OlusturmaTarihi)
            .ToListAsync();
    }

    public async Task<List<Kiralama>> TumKiralamalariGetirAsync(KiralamaDurumu? durumFiltresi = null, bool sadeceGecikmis = false, string? arama = null)
    {
        await using var db = new AppDbContext(_dbOptions);
        var query = db.Kiralamalar
            .AsNoTracking()
            .Include(k => k.Musteri)
            .Include(k => k.Arac)
            .Include(k => k.IslemYapanPersonel)
            .AsQueryable();

        if (durumFiltresi.HasValue)
            query = query.Where(k => k.Durum == durumFiltresi.Value);

        var liste = await query.OrderByDescending(k => k.OlusturmaTarihi).ToListAsync();

        if (sadeceGecikmis)
            liste = liste.Where(k => k.GecikmisMi).ToList();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var q = arama.Trim().ToLowerInvariant();
            liste = liste.Where(k =>
                k.Id.ToString().Contains(q) ||
                (k.Musteri?.AdSoyad.ToLowerInvariant().Contains(q) ?? false) ||
                (k.Musteri?.Eposta.ToLowerInvariant().Contains(q) ?? false) ||
                (k.Musteri?.Telefon.ToLowerInvariant().Contains(q) ?? false) ||
                (k.Arac?.Plaka.ToLowerInvariant().Contains(q) ?? false) ||
                (k.Arac?.Marka.ToLowerInvariant().Contains(q) ?? false) ||
                (k.Arac?.Model.ToLowerInvariant().Contains(q) ?? false)).ToList();
        }

        return liste;
    }

    public async Task<GunlukIslemOzeti> GunlukOzetGetirAsync(DateTime? tarih = null)
    {
        var gun = (tarih ?? DateTime.Today).Date;

        await using var db = new AppDbContext(_dbOptions);
        var tumu = await db.Kiralamalar
            .AsNoTracking()
            .Include(k => k.Musteri)
            .Include(k => k.Arac)
            .ToListAsync();

        return new GunlukIslemOzeti
        {
            BugunTeslimEdilenler = tumu
                .Where(k => k.TeslimTarihi.HasValue && k.TeslimTarihi.Value.Date == gun)
                .OrderByDescending(k => k.TeslimTarihi)
                .ToList(),

            BugunIadeEdilenler = tumu
                .Where(k => k.IadeTarihi.HasValue && k.IadeTarihi.Value.Date == gun)
                .OrderByDescending(k => k.IadeTarihi)
                .ToList(),

            TeslimiBeklenenler = tumu
                .Where(k => k.Durum == KiralamaDurumu.Onaylandi && k.BaslangicTarihi.Date <= gun)
                .OrderBy(k => k.BaslangicTarihi)
                .ToList(),

            IadesiGecikenler = tumu
                .Where(k => k.Durum == KiralamaDurumu.Kiralandi && k.BitisTarihi.Date < gun)
                .OrderBy(k => k.BitisTarihi)
                .ToList()
        };
    }
}
