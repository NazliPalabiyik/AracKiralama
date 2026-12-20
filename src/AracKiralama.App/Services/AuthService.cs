using AracKiralama.App.Data;
using AracKiralama.App.Models;
using Microsoft.EntityFrameworkCore;

namespace AracKiralama.App.Services;

public class AuthService
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public AuthService(DbContextOptions<AppDbContext> dbOptions)
    {
        _dbOptions = dbOptions;
    }

    public async Task<ServiceResult<Kullanici>> GirisYapAsync(string eposta, string parola)
    {
        if (string.IsNullOrWhiteSpace(eposta))
            return ServiceResult<Kullanici>.Hata("E-posta alanı boş bırakılamaz.");

        if (string.IsNullOrWhiteSpace(parola))
            return ServiceResult<Kullanici>.Hata("Parola alanı boş bırakılamaz.");

        var normalizedEmail = eposta.Trim().ToLowerInvariant();

        await using var db = new AppDbContext(_dbOptions);
        var kullanici = await db.Kullanicilar
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Eposta.ToLower() == normalizedEmail);

        if (kullanici is null || !PasswordHasher.Verify(parola, kullanici.ParolaHash))
            return ServiceResult<Kullanici>.Hata("E-posta veya parola hatalı.");

        if (!kullanici.AktifMi)
            return ServiceResult<Kullanici>.Hata("Hesabınız pasif durumdadır. Lütfen yönetici ile iletişime geçiniz.");

        return ServiceResult<Kullanici>.Ok(kullanici, $"Hoş geldiniz, {kullanici.AdSoyad}!");
    }

    public async Task<ServiceResult<Kullanici>> KayitOlAsync(
        string adSoyad,
        string eposta,
        string parola,
        string telefon)
    {
        var dogrulama = ValidationService.KullaniciKayitDogrula(adSoyad, eposta, parola, telefon);
        if (!dogrulama.Basarili)
            return ServiceResult<Kullanici>.Hata(dogrulama.Mesaj);

        var normalizedEmail = eposta.Trim().ToLowerInvariant();

        await using var db = new AppDbContext(_dbOptions);
        var mevcut = await db.Kullanicilar.AnyAsync(u => u.Eposta.ToLower() == normalizedEmail);
        if (mevcut)
            return ServiceResult<Kullanici>.Hata("Bu e-posta adresi ile kayıtlı bir hesap zaten mevcut.");

        var yeniKullanici = new Kullanici
        {
            AdSoyad = adSoyad.Trim(),
            Eposta = normalizedEmail,
            ParolaHash = PasswordHasher.Hash(parola),
            Telefon = telefon.Trim(),
            Rol = KullaniciRolu.Musteri,
            AktifMi = true,
            OlusturmaTarihi = DateTime.Now
        };

        db.Kullanicilar.Add(yeniKullanici);
        await db.SaveChangesAsync();

        return ServiceResult<Kullanici>.Ok(yeniKullanici, "Kayıt başarıyla tamamlandı! Giriş yapabilirsiniz.");
    }
}
