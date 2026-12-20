using System.Text.RegularExpressions;

namespace AracKiralama.App.Services;

public static partial class ValidationService
{
    public const string ParolaHataMesaji =
        "Parola en az 8 karakter olmalı ve bir büyük harf, bir küçük harf ile bir sayı içermelidir.";

    public const string AracMusaitDegilMesaji =
        "Bu araç seçilen tarih aralığında müsait değildir.";

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EmailRegex();

    public static ServiceResult KullaniciKayitDogrula(string adSoyad, string eposta, string parola, string telefon)
    {
        if (string.IsNullOrWhiteSpace(adSoyad))
            return ServiceResult.Hata("Ad-soyad alanı boş bırakılamaz.");

        if (adSoyad.Trim().Length < 3)
            return ServiceResult.Hata("Ad-soyad en az 3 karakter olmalıdır.");

        if (string.IsNullOrWhiteSpace(eposta))
            return ServiceResult.Hata("E-posta alanı boş bırakılamaz.");

        if (!EmailRegex().IsMatch(eposta.Trim()))
            return ServiceResult.Hata("Geçerli bir e-posta adresi giriniz.");

        if (string.IsNullOrWhiteSpace(telefon))
            return ServiceResult.Hata("Telefon alanı boş bırakılamaz.");

        var rakamSayisi = telefon.Count(char.IsDigit);
        if (rakamSayisi < 10 || rakamSayisi > 15)
            return ServiceResult.Hata("Geçerli bir telefon numarası giriniz (10-15 rakam).");

        var parolaSonuc = ParolaDogrula(parola);
        if (!parolaSonuc.Basarili)
            return parolaSonuc;

        return ServiceResult.Ok();
    }

    public static ServiceResult ParolaDogrula(string? parola)
    {
        if (string.IsNullOrEmpty(parola) ||
            parola.Length < 8 ||
            !parola.Any(char.IsUpper) ||
            !parola.Any(char.IsLower) ||
            !parola.Any(char.IsDigit))
        {
            return ServiceResult.Hata(ParolaHataMesaji);
        }

        return ServiceResult.Ok();
    }

    public static (int Puan, string Etiket, string Renk) ParolaGucuHesapla(string? parola)
    {
        if (string.IsNullOrEmpty(parola))
            return (0, "Parola giriniz", "#94A3B8");

        var puan = 0;
        if (parola.Length >= 8) puan += 25;
        if (parola.Any(char.IsUpper)) puan += 25;
        if (parola.Any(char.IsLower)) puan += 25;
        if (parola.Any(char.IsDigit)) puan += 25;

        return puan switch
        {
            <= 25 => (puan, "Zayıf", "#DC2626"),
            <= 50 => (puan, "Orta", "#D97706"),
            <= 75 => (puan, "İyi", "#2563EB"),
            _ => (100, "Güçlü", "#16A34A")
        };
    }

    public static ServiceResult KiralamaTarihDogrula(DateTime baslangic, DateTime bitis, DateTime? bugun = null)
    {
        var referansBugun = (bugun ?? DateTime.Today).Date;

        if (baslangic.Date < referansBugun)
            return ServiceResult.Hata("Başlangıç tarihi geçmiş bir tarih olamaz.");

        if (bitis.Date <= baslangic.Date)
            return ServiceResult.Hata("Bitiş tarihi başlangıç tarihine eşit veya önce olamaz.");

        return ServiceResult.Ok();
    }

    public static (int GunSayisi, decimal ToplamUcret) UcretHesapla(DateTime baslangic, DateTime bitis, decimal gunlukUcret)
    {
        var gunSayisi = (bitis.Date - baslangic.Date).Days;
        if (gunSayisi <= 0 || gunlukUcret <= 0)
            return (0, 0m);

        return (gunSayisi, gunSayisi * gunlukUcret);
    }

    public static ServiceResult AracDogrula(
        string plaka,
        string marka,
        string model,
        int modelYili,
        string kategori,
        string yakitTuru,
        string vitesTuru,
        int kilometre,
        decimal gunlukUcret)
    {
        if (string.IsNullOrWhiteSpace(plaka))
            return ServiceResult.Hata("Plaka alanı boş bırakılamaz.");

        if (string.IsNullOrWhiteSpace(marka))
            return ServiceResult.Hata("Marka alanı boş bırakılamaz.");

        if (string.IsNullOrWhiteSpace(model))
            return ServiceResult.Hata("Model alanı boş bırakılamaz.");

        var maxYil = DateTime.Now.Year + 1;
        if (modelYili < 1990 || modelYili > maxYil)
            return ServiceResult.Hata($"Model yılı 1990 ile {maxYil} arasında olmalıdır.");

        if (string.IsNullOrWhiteSpace(kategori))
            return ServiceResult.Hata("Kategori seçilmelidir.");

        if (string.IsNullOrWhiteSpace(yakitTuru))
            return ServiceResult.Hata("Yakıt türü seçilmelidir.");

        if (string.IsNullOrWhiteSpace(vitesTuru))
            return ServiceResult.Hata("Vites türü seçilmelidir.");

        if (kilometre < 0)
            return ServiceResult.Hata("Kilometre sıfırdan küçük olamaz.");

        if (gunlukUcret <= 0)
            return ServiceResult.Hata("Günlük ücret pozitif bir değer olmalıdır.");

        return ServiceResult.Ok();
    }

    public static string PlakaNormalizeEt(string plaka) =>
        Regex.Replace(plaka.Trim().ToUpperInvariant(), @"\s+", " ");
}
