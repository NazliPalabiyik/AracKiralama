namespace AracKiralama.App.Models;

public enum KullaniciRolu
{
    Musteri = 0,
    Personel = 1,
    Yonetici = 2
}

public enum AracDurumu
{
    Musait = 0,
    Bakimda = 1,
    Pasif = 2
}

public enum KiralamaDurumu
{
    Beklemede = 0,
    Onaylandi = 1,
    Kiralandi = 2,
    IadeEdildi = 3,
    Reddedildi = 4,
    IptalEdildi = 5
}

public enum RaporDonemi
{
    Gunluk = 0,
    Haftalik = 1,
    Aylik = 2,
    TumZamanlar = 3
}

public static class EnumExtensions
{
    public static string ToDisplayName(this KullaniciRolu rol) => rol switch
    {
        KullaniciRolu.Musteri => "Müşteri",
        KullaniciRolu.Personel => "Araç Kiralama Personeli",
        KullaniciRolu.Yonetici => "Yönetici",
        _ => rol.ToString()
    };

    public static string ToDisplayName(this AracDurumu durum) => durum switch
    {
        AracDurumu.Musait => "Müsait",
        AracDurumu.Bakimda => "Bakımda",
        AracDurumu.Pasif => "Pasif",
        _ => durum.ToString()
    };

    public static string ToBadgeBackground(this AracDurumu durum) => durum switch
    {
        AracDurumu.Musait => "#DCFCE7",
        AracDurumu.Bakimda => "#FEF3C7",
        AracDurumu.Pasif => "#F1F5F9",
        _ => "#F1F5F9"
    };

    public static string ToBadgeForeground(this AracDurumu durum) => durum switch
    {
        AracDurumu.Musait => "#166534",
        AracDurumu.Bakimda => "#92400E",
        AracDurumu.Pasif => "#475569",
        _ => "#475569"
    };

    public static string ToDisplayName(this KiralamaDurumu durum) => durum switch
    {
        KiralamaDurumu.Beklemede => "Beklemede",
        KiralamaDurumu.Onaylandi => "Onaylandı",
        KiralamaDurumu.Kiralandi => "Kiralandı",
        KiralamaDurumu.IadeEdildi => "İade Edildi",
        KiralamaDurumu.Reddedildi => "Reddedildi",
        KiralamaDurumu.IptalEdildi => "İptal Edildi",
        _ => durum.ToString()
    };

    public static string ToBadgeBackground(this KiralamaDurumu durum, bool gecikmis = false)
    {
        if (gecikmis) return "#FEE2E2";
        return durum switch
        {
            KiralamaDurumu.Beklemede => "#FEF3C7",
            KiralamaDurumu.Onaylandi => "#DBEAFE",
            KiralamaDurumu.Kiralandi => "#E0E7FF",
            KiralamaDurumu.IadeEdildi => "#DCFCE7",
            KiralamaDurumu.Reddedildi => "#FEE2E2",
            KiralamaDurumu.IptalEdildi => "#F1F5F9",
            _ => "#F1F5F9"
        };
    }

    public static string ToBadgeForeground(this KiralamaDurumu durum, bool gecikmis = false)
    {
        if (gecikmis) return "#991B1B";
        return durum switch
        {
            KiralamaDurumu.Beklemede => "#92400E",
            KiralamaDurumu.Onaylandi => "#1E40AF",
            KiralamaDurumu.Kiralandi => "#3730A3",
            KiralamaDurumu.IadeEdildi => "#166534",
            KiralamaDurumu.Reddedildi => "#991B1B",
            KiralamaDurumu.IptalEdildi => "#475569",
            _ => "#475569"
        };
    }

    public static string ToDisplayName(this RaporDonemi donem) => donem switch
    {
        RaporDonemi.Gunluk => "Günlük (Bugün)",
        RaporDonemi.Haftalik => "Haftalık (Son 7 Gün)",
        RaporDonemi.Aylik => "Aylık (Son 30 Gün)",
        RaporDonemi.TumZamanlar => "Tüm Zamanlar",
        _ => donem.ToString()
    };
}
