using AracKiralama.App.Data;
using AracKiralama.App.Models;
using Microsoft.EntityFrameworkCore;

namespace AracKiralama.App.Services;

public class UserService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public UserService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    public async Task<List<Kullanici>> ListeleAsync(KullaniciRolu? rolFiltresi = null, string? arama = null)
    {
        await using var db = new AppDbContext(_dbOptions);
        var query = db.Kullanicilar.AsNoTracking().AsQueryable();

        if (rolFiltresi.HasValue)
            query = query.Where(u => u.Rol == rolFiltresi.Value);

        var liste = await query.OrderBy(u => u.Rol).ThenBy(u => u.AdSoyad).ToListAsync();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var q = arama.Trim().ToLowerInvariant();
            liste = liste.Where(u =>
                u.AdSoyad.ToLowerInvariant().Contains(q) ||
                u.Eposta.ToLowerInvariant().Contains(q) ||
                u.Telefon.ToLowerInvariant().Contains(q)).ToList();
        }

        return liste;
    }

    public async Task<ServiceResult<Kullanici>> KullaniciEkleAsync(
        string adSoyad,
        string eposta,
        string parola,
        string telefon,
        KullaniciRolu rol,
        Kullanici? islemYapan = null)
    {
        if (islemYapan is not null && islemYapan.Rol != KullaniciRolu.Yonetici)
            return ServiceResult<Kullanici>.Hata("Bu işlem için yönetici yetkisi gereklidir.");

        var dogrulama = ValidationService.KullaniciKayitDogrula(adSoyad, eposta, parola, telefon);
        if (!dogrulama.Basarili)
            return ServiceResult<Kullanici>.Hata(dogrulama.Mesaj);

        var normalizedEmail = eposta.Trim().ToLowerInvariant();

        await using var db = new AppDbContext(_dbOptions);
        if (await db.Kullanicilar.AnyAsync(u => u.Eposta.ToLower() == normalizedEmail))
            return ServiceResult<Kullanici>.Hata("Bu e-posta adresi sistemde zaten kayıtlıdır.");

        var kullanici = new Kullanici
        {
            AdSoyad = adSoyad.Trim(),
            Eposta = normalizedEmail,
            ParolaHash = PasswordHasher.Hash(parola),
            Telefon = telefon.Trim(),
            Rol = rol,
            AktifMi = true,
            OlusturmaTarihi = DateTime.Now
        };

        db.Kullanicilar.Add(kullanici);
        await db.SaveChangesAsync();

        return ServiceResult<Kullanici>.Ok(kullanici, $"{kullanici.AdSoyad} ({rol.ToDisplayName()}) eklendi.");
    }

    public async Task<ServiceResult> RolGuncelleAsync(int hedefKullaniciId, KullaniciRolu yeniRol, Kullanici islemYapan)
    {
        if (islemYapan.Rol != KullaniciRolu.Yonetici)
            return ServiceResult.Hata("Bu işlem için yönetici yetkisi gereklidir.");

        if (hedefKullaniciId == islemYapan.Id && yeniRol != KullaniciRolu.Yonetici)
            return ServiceResult.Hata("Kendi yönetici rolünüzü düşüremezsiniz.");

        await using var db = new AppDbContext(_dbOptions);
        var kullanici = await db.Kullanicilar.FirstOrDefaultAsync(u => u.Id == hedefKullaniciId);
        if (kullanici is null)
            return ServiceResult.Hata("Kullanıcı bulunamadı.");

        kullanici.Rol = yeniRol;
        await db.SaveChangesAsync();
        return ServiceResult.Ok($"{kullanici.AdSoyad} kullanıcısının rolü '{yeniRol.ToDisplayName()}' yapıldı.");
    }

    public async Task<ServiceResult> AktiflikDegistirAsync(int hedefKullaniciId, bool aktifMi, Kullanici islemYapan)
    {
        if (islemYapan.Rol != KullaniciRolu.Yonetici)
            return ServiceResult.Hata("Bu işlem için yönetici yetkisi gereklidir.");

        if (hedefKullaniciId == islemYapan.Id && !aktifMi)
            return ServiceResult.Hata("Kendi hesabınızı pasifleştiremezsiniz.");

        await using var db = new AppDbContext(_dbOptions);
        var kullanici = await db.Kullanicilar.FirstOrDefaultAsync(u => u.Id == hedefKullaniciId);
        if (kullanici is null)
            return ServiceResult.Hata("Kullanıcı bulunamadı.");

        kullanici.AktifMi = aktifMi;
        await db.SaveChangesAsync();
        return ServiceResult.Ok($"{kullanici.AdSoyad} hesabı {(aktifMi ? "aktif" : "pasif")} duruma getirildi.");
    }

    public async Task<ServiceResult> KaldirAsync(int hedefKullaniciId, Kullanici islemYapan)
    {
        if (islemYapan.Rol != KullaniciRolu.Yonetici)
            return ServiceResult.Hata("Bu işlem için yönetici yetkisi gereklidir.");

        if (hedefKullaniciId == islemYapan.Id)
            return ServiceResult.Hata("Kendi hesabınızı silemezsiniz.");

        await using var db = new AppDbContext(_dbOptions);
        var kullanici = await db.Kullanicilar.FirstOrDefaultAsync(u => u.Id == hedefKullaniciId);
        if (kullanici is null)
            return ServiceResult.Hata("Kullanıcı bulunamadı.");

        var musteriKiralamasiVar = await db.Kiralamalar.AnyAsync(k => k.MusteriId == hedefKullaniciId);
        if (musteriKiralamasiVar)
        {
            kullanici.AktifMi = false;
            await db.SaveChangesAsync();
            return ServiceResult.Ok(
                $"{kullanici.AdSoyad} geçmiş kiralama kayıtlarına sahip olduğu için pasifleştirildi.");
        }

        db.Kullanicilar.Remove(kullanici);
        await db.SaveChangesAsync();
        return ServiceResult.Ok($"{kullanici.AdSoyad} sistemden kaldırıldı.");
    }
}
