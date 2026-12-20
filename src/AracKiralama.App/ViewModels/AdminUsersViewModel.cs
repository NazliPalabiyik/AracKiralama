using System.Collections.ObjectModel;
using AracKiralama.App.Models;
using AracKiralama.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralama.App.ViewModels;

public partial class AdminUsersViewModel : ViewModelBase
{
    private readonly UserService _userService;
    private readonly Kullanici _yonetici;

    public ObservableCollection<Kullanici> Kullanicilar { get; } = new();
    public ObservableCollection<string> RolFiltreleri { get; } = new(["Tümü", "Müşteri", "Personel", "Yönetici"]);
    public ObservableCollection<KullaniciRolu> RolSecenekleri { get; } = new(
        [KullaniciRolu.Musteri, KullaniciRolu.Personel, KullaniciRolu.Yonetici]);

    [ObservableProperty] private string _aramaMetni = string.Empty;
    [ObservableProperty] private string _seciliRolFiltresi = "Tümü";
    [ObservableProperty] private Kullanici? _seciliKullanici;
    [ObservableProperty] private KullaniciRolu _atanacakRol = KullaniciRolu.Personel;

    // Yeni Personel / Kullanıcı Ekleme Formu
    [ObservableProperty] private string _yeniAdSoyad = string.Empty;
    [ObservableProperty] private string _yeniEposta = string.Empty;
    [ObservableProperty] private string _yeniTelefon = string.Empty;
    [ObservableProperty] private string _yeniParola = string.Empty;
    [ObservableProperty] private KullaniciRolu _yeniRol = KullaniciRolu.Personel;

    [ObservableProperty] private Kullanici? _kaldirmaOnayBekleyen;

    public bool SecimVarMi => SeciliKullanici is not null;
    public bool KaldirmaOnayAcikMi => KaldirmaOnayBekleyen is not null;

    public AdminUsersViewModel(UserService userService, Kullanici yonetici)
    {
        _userService = userService;
        _yonetici = yonetici;
    }

    partial void OnAramaMetniChanged(string value) => _ = YukleAsync();
    partial void OnSeciliRolFiltresiChanged(string value) => _ = YukleAsync();
    partial void OnKaldirmaOnayBekleyenChanged(Kullanici? value) => OnPropertyChanged(nameof(KaldirmaOnayAcikMi));

    partial void OnSeciliKullaniciChanged(Kullanici? value)
    {
        OnPropertyChanged(nameof(SecimVarMi));
        if (value is not null)
            AtanacakRol = value.Rol;
    }

    [RelayCommand]
    public async Task YukleAsync()
    {
        YukleniyorMu = true;
        try
        {
            var oncekiId = SeciliKullanici?.Id;
            KullaniciRolu? rol = SeciliRolFiltresi switch
            {
                "Müşteri" => KullaniciRolu.Musteri,
                "Personel" => KullaniciRolu.Personel,
                "Yönetici" => KullaniciRolu.Yonetici,
                _ => null
            };

            var liste = await _userService.ListeleAsync(rol, AramaMetni);
            Kullanicilar.Clear();
            foreach (var u in liste)
                Kullanicilar.Add(u);

            SeciliKullanici = oncekiId.HasValue
                ? Kullanicilar.FirstOrDefault(u => u.Id == oncekiId.Value) ?? Kullanicilar.FirstOrDefault()
                : Kullanicilar.FirstOrDefault();
        }
        finally
        {
            YukleniyorMu = false;
        }
    }

    [RelayCommand]
    private async Task KullaniciEkleAsync()
    {
        MesajlariTemizle();
        var sonuc = await _userService.KullaniciEkleAsync(
            YeniAdSoyad, YeniEposta, YeniParola, YeniTelefon, YeniRol, _yonetici);

        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        YeniAdSoyad = string.Empty;
        YeniEposta = string.Empty;
        YeniTelefon = string.Empty;
        YeniParola = string.Empty;
        YeniRol = KullaniciRolu.Personel;

        BilgiGoster(sonuc.Mesaj);
        await YukleAsync();
    }

    [RelayCommand]
    private async Task RolGuncelleAsync()
    {
        if (SeciliKullanici is null) return;
        MesajlariTemizle();

        var sonuc = await _userService.RolGuncelleAsync(SeciliKullanici.Id, AtanacakRol, _yonetici);
        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        BilgiGoster(sonuc.Mesaj);
        await YukleAsync();
    }

    [RelayCommand]
    private async Task AktiflikDegistirAsync()
    {
        if (SeciliKullanici is null) return;
        MesajlariTemizle();

        var sonuc = await _userService.AktiflikDegistirAsync(SeciliKullanici.Id, !SeciliKullanici.AktifMi, _yonetici);
        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        BilgiGoster(sonuc.Mesaj);
        await YukleAsync();
    }

    [RelayCommand]
    private void KaldirOnayAc()
    {
        if (SeciliKullanici is null) return;
        KaldirmaOnayBekleyen = SeciliKullanici;
    }

    [RelayCommand]
    private void KaldirVazgec() => KaldirmaOnayBekleyen = null;

    [RelayCommand]
    private async Task KaldirOnaylaAsync()
    {
        if (KaldirmaOnayBekleyen is null) return;
        var id = KaldirmaOnayBekleyen.Id;
        KaldirmaOnayBekleyen = null;

        var sonuc = await _userService.KaldirAsync(id, _yonetici);
        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        BilgiGoster(sonuc.Mesaj);
        await YukleAsync();
    }
}
