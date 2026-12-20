using System.Collections.ObjectModel;
using AracKiralama.App.Models;
using AracKiralama.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralama.App.ViewModels;

public partial class NavItemViewModel : ObservableObject
{
    public string Anahtar { get; init; } = string.Empty;
    public string Baslik { get; init; } = string.Empty;
    public string Ikon { get; init; } = string.Empty;

    [ObservableProperty]
    private bool _aktifMi;
}

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly AuthService _authService;
    private readonly VehicleService _vehicleService;
    private readonly RentalService _rentalService;
    private readonly UserService _userService;
    private readonly ReportService _reportService;

    [ObservableProperty]
    private Kullanici? _aktifKullanici;

    [ObservableProperty]
    private ViewModelBase? _mevcutSayfa;

    [ObservableProperty]
    private string _aktifSayfaBasligi = "Giriş";

    public ObservableCollection<NavItemViewModel> MenuOgeleri { get; } = new();

    public bool OturumAcikMi => AktifKullanici is not null;
    public bool OturumKapaliMi => AktifKullanici is null;
    public string KullaniciAdSoyad => AktifKullanici?.AdSoyad ?? string.Empty;
    public string KullaniciRolAdi => AktifKullanici?.RolAdi ?? string.Empty;
    public string KullaniciBasHarfleri
    {
        get
        {
            if (string.IsNullOrWhiteSpace(AktifKullanici?.AdSoyad)) return "AK";
            var parcalar = AktifKullanici.AdSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parcalar.Length >= 2
                ? $"{parcalar[0][0]}{parcalar[^1][0]}".ToUpperInvariant()
                : AktifKullanici.AdSoyad[..Math.Min(2, AktifKullanici.AdSoyad.Length)].ToUpperInvariant();
        }
    }

    public MainWindowViewModel(
        AuthService authService,
        VehicleService vehicleService,
        RentalService rentalService,
        UserService userService,
        ReportService reportService)
    {
        _authService = authService;
        _vehicleService = vehicleService;
        _rentalService = rentalService;
        _userService = userService;
        _reportService = reportService;

        GirisEkraninaGit();
    }

    partial void OnAktifKullaniciChanged(Kullanici? value)
    {
        OnPropertyChanged(nameof(OturumAcikMi));
        OnPropertyChanged(nameof(OturumKapaliMi));
        OnPropertyChanged(nameof(KullaniciAdSoyad));
        OnPropertyChanged(nameof(KullaniciRolAdi));
        OnPropertyChanged(nameof(KullaniciBasHarfleri));
    }

    private void GirisEkraninaGit()
    {
        AktifKullanici = null;
        MenuOgeleri.Clear();
        AktifSayfaBasligi = "Giriş ve Kayıt";
        MevcutSayfa = new AuthViewModel(_authService, OnLoginSuccess);
    }

    private void OnLoginSuccess(Kullanici kullanici)
    {
        AktifKullanici = kullanici;
        MenuyuOlustur(kullanici.Rol);

        if (MenuOgeleri.Count > 0)
            SayfayaGit(MenuOgeleri[0].Anahtar);
    }

    private void MenuyuOlustur(KullaniciRolu rol)
    {
        MenuOgeleri.Clear();

        switch (rol)
        {
            case KullaniciRolu.Musteri:
                MenuOgeleri.Add(new NavItemViewModel { Anahtar = "musteri-katalog", Baslik = "Araçları İncele", Ikon = "🚗" });
                MenuOgeleri.Add(new NavItemViewModel { Anahtar = "musteri-kiralamalar", Baslik = "Kiralamalarım", Ikon = "📋" });
                break;

            case KullaniciRolu.Personel:
                MenuOgeleri.Add(new NavItemViewModel { Anahtar = "personel-talepler", Baslik = "Kiralama Talepleri", Ikon = "📑" });
                MenuOgeleri.Add(new NavItemViewModel { Anahtar = "personel-ozet", Baslik = "Günlük İşlem Özeti", Ikon = "📅" });
                break;

            case KullaniciRolu.Yonetici:
                MenuOgeleri.Add(new NavItemViewModel { Anahtar = "yonetici-filo", Baslik = "Araç Filosu", Ikon = "🚘" });
                MenuOgeleri.Add(new NavItemViewModel { Anahtar = "yonetici-kullanicilar", Baslik = "Kullanıcı Yönetimi", Ikon = "👥" });
                MenuOgeleri.Add(new NavItemViewModel { Anahtar = "yonetici-raporlar", Baslik = "Raporlar & Analiz", Ikon = "📊" });
                break;
        }

        MenuOgeleri.Add(new NavItemViewModel { Anahtar = "yardim", Baslik = "Yardım & Kılavuz", Ikon = "❓" });
    }

    [RelayCommand]
    private void SayfayaGit(string? anahtar)
    {
        if (AktifKullanici is null || string.IsNullOrWhiteSpace(anahtar))
            return;

        // Rol bazlı sıkı yetkilendirme koruması
        var izinli = MenuOgeleri.Any(m => m.Anahtar == anahtar);
        if (!izinli) return;

        foreach (var item in MenuOgeleri)
            item.AktifMi = item.Anahtar == anahtar;

        switch (anahtar)
        {
            case "musteri-katalog":
                AktifSayfaBasligi = "Araç Arama ve Kiralama";
                var katalogVm = new CustomerCatalogViewModel(
                    _vehicleService,
                    _rentalService,
                    AktifKullanici,
                    () => SayfayaGit("musteri-kiralamalar"));
                MevcutSayfa = katalogVm;
                _ = katalogVm.YukleAsync();
                break;

            case "musteri-kiralamalar":
                AktifSayfaBasligi = "Kiralama Takip ve Geçmiş";
                var musteriKiralamaVm = new CustomerRentalsViewModel(_rentalService, AktifKullanici);
                MevcutSayfa = musteriKiralamaVm;
                _ = musteriKiralamaVm.YukleAsync();
                break;

            case "personel-talepler":
                AktifSayfaBasligi = "Kiralama Taleplerini Yönet";
                var personelTalepVm = new StaffRentalsViewModel(_rentalService, AktifKullanici);
                MevcutSayfa = personelTalepVm;
                _ = personelTalepVm.YukleAsync();
                break;

            case "personel-ozet":
                AktifSayfaBasligi = "Günlük İşlem Özeti";
                var ozetVm = new StaffDailySummaryViewModel(_rentalService);
                MevcutSayfa = ozetVm;
                _ = ozetVm.YukleAsync();
                break;

            case "yonetici-filo":
                AktifSayfaBasligi = "Araç Filosu Yönetimi";
                var filoVm = new AdminFleetViewModel(_vehicleService, AktifKullanici);
                MevcutSayfa = filoVm;
                _ = filoVm.YukleAsync();
                break;

            case "yonetici-kullanicilar":
                AktifSayfaBasligi = "Kullanıcı ve Rol Yönetimi";
                var kullaniciVm = new AdminUsersViewModel(_userService, AktifKullanici);
                MevcutSayfa = kullaniciVm;
                _ = kullaniciVm.YukleAsync();
                break;

            case "yonetici-raporlar":
                AktifSayfaBasligi = "Raporlar ve Analizler";
                var raporVm = new AdminReportsViewModel(_reportService);
                MevcutSayfa = raporVm;
                _ = raporVm.YukleAsync();
                break;

            case "yardim":
                AktifSayfaBasligi = "Yardım ve Kullanım Kılavuzu";
                MevcutSayfa = new HelpViewModel(AktifKullanici.Rol);
                break;
        }
    }

    [RelayCommand]
    private void CikisYap()
    {
        GirisEkraninaGit();
    }
}
