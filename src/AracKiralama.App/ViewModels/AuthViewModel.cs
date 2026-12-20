using AracKiralama.App.Models;
using AracKiralama.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralama.App.ViewModels;

public partial class AuthViewModel : ViewModelBase
{
    private readonly AuthService _authService;
    private readonly Action<Kullanici> _onLoginSuccess;

    [ObservableProperty]
    private bool _kayitModuMu;

    // Giriş Alanları
    [ObservableProperty]
    private string _girisEposta = string.Empty;

    [ObservableProperty]
    private string _girisParola = string.Empty;

    // Kayıt Alanları
    [ObservableProperty]
    private string _kayitAdSoyad = string.Empty;

    [ObservableProperty]
    private string _kayitEposta = string.Empty;

    [ObservableProperty]
    private string _kayitTelefon = string.Empty;

    [ObservableProperty]
    private string _kayitParola = string.Empty;

    [ObservableProperty]
    private int _parolaGucuPuan;

    [ObservableProperty]
    private string _parolaGucuEtiket = "Parola giriniz";

    [ObservableProperty]
    private string _parolaGucuRenk = "#94A3B8";

    public bool GirisModuMu => !KayitModuMu;

    public AuthViewModel(AuthService authService, Action<Kullanici> onLoginSuccess)
    {
        _authService = authService;
        _onLoginSuccess = onLoginSuccess;
    }

    partial void OnKayitModuMuChanged(bool value)
    {
        OnPropertyChanged(nameof(GirisModuMu));
        MesajlariTemizle();
    }

    partial void OnKayitParolaChanged(string value)
    {
        var (puan, etiket, renk) = ValidationService.ParolaGucuHesapla(value);
        ParolaGucuPuan = puan;
        ParolaGucuEtiket = etiket;
        ParolaGucuRenk = renk;
    }

    [RelayCommand]
    private void GirisModunaGec() => KayitModuMu = false;

    [RelayCommand]
    private void KayitModunaGec() => KayitModuMu = true;

    [RelayCommand]
    private async Task GirisYapAsync()
    {
        MesajlariTemizle();
        YukleniyorMu = true;
        try
        {
            var sonuc = await _authService.GirisYapAsync(GirisEposta, GirisParola);
            if (!sonuc.Basarili || sonuc.Veri is null)
            {
                HataGoster(sonuc.Mesaj);
                return;
            }

            _onLoginSuccess(sonuc.Veri);
        }
        finally
        {
            YukleniyorMu = false;
        }
    }

    [RelayCommand]
    private async Task KayitOlAsync()
    {
        MesajlariTemizle();
        YukleniyorMu = true;
        try
        {
            var sonuc = await _authService.KayitOlAsync(KayitAdSoyad, KayitEposta, KayitParola, KayitTelefon);
            if (!sonuc.Basarili)
            {
                HataGoster(sonuc.Mesaj);
                return;
            }

            var eposta = KayitEposta.Trim();
            KayitAdSoyad = string.Empty;
            KayitEposta = string.Empty;
            KayitTelefon = string.Empty;
            KayitParola = string.Empty;

            KayitModuMu = false;
            GirisEposta = eposta;
            GirisParola = string.Empty;
            BilgiGoster(sonuc.Mesaj);
        }
        finally
        {
            YukleniyorMu = false;
        }
    }

    [RelayCommand]
    private void DemoDoldur(string rol)
    {
        KayitModuMu = false;
        MesajlariTemizle();
        switch (rol)
        {
            case "Musteri":
                GirisEposta = "musteri@arackiralama.com";
                GirisParola = "Musteri123";
                break;
            case "Personel":
                GirisEposta = "personel@arackiralama.com";
                GirisParola = "Personel123";
                break;
            case "Yonetici":
                GirisEposta = "yonetici@arackiralama.com";
                GirisParola = "Yonetici123";
                break;
        }
    }
}
