using System.Collections.ObjectModel;
using AracKiralama.App.Models;
using AracKiralama.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralama.App.ViewModels;

public partial class CustomerRentalsViewModel : ViewModelBase
{
    private readonly RentalService _rentalService;
    private readonly Kullanici _musteri;
    private List<Kiralama> _tumKayitlar = [];

    public ObservableCollection<Kiralama> Kiralamalar { get; } = new();
    public ObservableCollection<string> FiltreSecenekleri { get; } = new(
    [
        "Tümü", "Beklemede", "Onaylandı", "Kiralandı", "İade Edildi", "Reddedildi / İptal"
    ]);

    [ObservableProperty] private string _seciliFiltre = "Tümü";
    [ObservableProperty] private Kiralama? _iptalOnayBekleyen;
    [ObservableProperty] private string _iptalNedeni = string.Empty;

    public bool IptalOnayAcikMi => IptalOnayBekleyen is not null;
    public bool ListeBosMu => Kiralamalar.Count == 0 && !YukleniyorMu;

    public CustomerRentalsViewModel(RentalService rentalService, Kullanici musteri)
    {
        _rentalService = rentalService;
        _musteri = musteri;
    }

    partial void OnSeciliFiltreChanged(string value) => FiltreyiUygula();
    partial void OnIptalOnayBekleyenChanged(Kiralama? value) => OnPropertyChanged(nameof(IptalOnayAcikMi));

    [RelayCommand]
    public async Task YukleAsync()
    {
        YukleniyorMu = true;
        try
        {
            _tumKayitlar = await _rentalService.MusteriKiralamalariniGetirAsync(_musteri.Id);
            FiltreyiUygula();
        }
        finally
        {
            YukleniyorMu = false;
            OnPropertyChanged(nameof(ListeBosMu));
        }
    }

    private void FiltreyiUygula()
    {
        IEnumerable<Kiralama> filtreli = SeciliFiltre switch
        {
            "Beklemede" => _tumKayitlar.Where(k => k.Durum == KiralamaDurumu.Beklemede),
            "Onaylandı" => _tumKayitlar.Where(k => k.Durum == KiralamaDurumu.Onaylandi),
            "Kiralandı" => _tumKayitlar.Where(k => k.Durum == KiralamaDurumu.Kiralandi),
            "İade Edildi" => _tumKayitlar.Where(k => k.Durum == KiralamaDurumu.IadeEdildi),
            "Reddedildi / İptal" => _tumKayitlar.Where(k => k.Durum is KiralamaDurumu.Reddedildi or KiralamaDurumu.IptalEdildi),
            _ => _tumKayitlar
        };

        Kiralamalar.Clear();
        foreach (var item in filtreli)
            Kiralamalar.Add(item);

        OnPropertyChanged(nameof(ListeBosMu));
    }

    [RelayCommand]
    private void IptalOnayAc(Kiralama? kiralama)
    {
        if (kiralama is null || !kiralama.MusteriIptalEdebilirMi) return;
        MesajlariTemizle();
        IptalNedeni = string.Empty;
        IptalOnayBekleyen = kiralama;
    }

    [RelayCommand]
    private void IptalVazgec()
    {
        IptalOnayBekleyen = null;
        IptalNedeni = string.Empty;
    }

    [RelayCommand]
    private async Task IptalOnaylaAsync()
    {
        if (IptalOnayBekleyen is null) return;

        var id = IptalOnayBekleyen.Id;
        var sonuc = await _rentalService.MusteriIptalEtAsync(id, _musteri.Id, IptalNedeni);
        IptalOnayBekleyen = null;

        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        BilgiGoster(sonuc.Mesaj);
        await YukleAsync();
    }
}
