using System.Collections.ObjectModel;
using AracKiralama.App.Models;
using AracKiralama.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralama.App.ViewModels;

public partial class StaffRentalsViewModel : ViewModelBase
{
    private readonly RentalService _rentalService;
    private readonly Kullanici _personel;

    public ObservableCollection<Kiralama> Kiralamalar { get; } = new();
    public ObservableCollection<string> DurumSecenekleri { get; } = new(
    [
        "Tümü", "Beklemede", "Onaylandı", "Kiralandı", "Gecikmiş", "İade Edildi", "Reddedildi", "İptal Edildi"
    ]);

    [ObservableProperty] private string _aramaMetni = string.Empty;
    [ObservableProperty] private string _seciliDurumFiltresi = "Tümü";
    [ObservableProperty] private Kiralama? _seciliKiralama;

    // Reddetme Formu
    [ObservableProperty] private string _redNedeni = string.Empty;

    // Teslim Formu
    [ObservableProperty] private DateTimeOffset? _teslimTarihi = new DateTimeOffset(DateTime.Today);
    [ObservableProperty] private string _teslimKilometresiMetni = string.Empty;
    [ObservableProperty] private string _teslimHasarNotu = string.Empty;

    // İade Formu
    [ObservableProperty] private DateTimeOffset? _iadeTarihi = new DateTimeOffset(DateTime.Today);
    [ObservableProperty] private string _iadeKilometresiMetni = string.Empty;
    [ObservableProperty] private string _iadeHasarNotu = string.Empty;
    [ObservableProperty] private string _tahminiGecikmeBilgisi = string.Empty;

    public bool SecimVarMi => SeciliKiralama is not null;
    public bool OnayRedPaneliAcik => SeciliKiralama?.Durum == KiralamaDurumu.Beklemede;
    public bool TeslimPaneliAcik => SeciliKiralama?.Durum == KiralamaDurumu.Onaylandi;
    public bool IadePaneliAcik => SeciliKiralama?.Durum == KiralamaDurumu.Kiralandi;
    public bool SaltOkunurPanelAcik => SeciliKiralama is not null &&
                                       SeciliKiralama.Durum is KiralamaDurumu.IadeEdildi or KiralamaDurumu.Reddedildi or KiralamaDurumu.IptalEdildi;

    public StaffRentalsViewModel(RentalService rentalService, Kullanici personel)
    {
        _rentalService = rentalService;
        _personel = personel;
    }

    partial void OnAramaMetniChanged(string value) => _ = YukleAsync();
    partial void OnSeciliDurumFiltresiChanged(string value) => _ = YukleAsync();
    partial void OnIadeTarihiChanged(DateTimeOffset? value) => GecikmeOnizlemeGuncelle();

    partial void OnSeciliKiralamaChanged(Kiralama? value)
    {
        OnPropertyChanged(nameof(SecimVarMi));
        OnPropertyChanged(nameof(OnayRedPaneliAcik));
        OnPropertyChanged(nameof(TeslimPaneliAcik));
        OnPropertyChanged(nameof(IadePaneliAcik));
        OnPropertyChanged(nameof(SaltOkunurPanelAcik));

        if (value is null) return;

        RedNedeni = string.Empty;
        TeslimTarihi = new DateTimeOffset(DateTime.Today);
        TeslimKilometresiMetni = (value.Arac?.Kilometre ?? 0).ToString();
        TeslimHasarNotu = string.Empty;

        IadeTarihi = new DateTimeOffset(DateTime.Today);
        IadeKilometresiMetni = (value.TeslimKilometresi ?? value.Arac?.Kilometre ?? 0).ToString();
        IadeHasarNotu = string.Empty;
        GecikmeOnizlemeGuncelle();
    }

    private void GecikmeOnizlemeGuncelle()
    {
        if (SeciliKiralama is null || SeciliKiralama.Durum != KiralamaDurumu.Kiralandi || !IadeTarihi.HasValue)
        {
            TahminiGecikmeBilgisi = string.Empty;
            return;
        }

        var gecikmeGun = Math.Max(0, (IadeTarihi.Value.Date - SeciliKiralama.BitisTarihi.Date).Days);
        if (gecikmeGun > 0)
        {
            var ucret = gecikmeGun * SeciliKiralama.GunlukUcretSnapshot;
            TahminiGecikmeBilgisi = $"⚠ {gecikmeGun} gün gecikme tespit edildi (Tahmini gecikme ücreti: {ucret:N0} ₺)";
        }
        else
        {
            TahminiGecikmeBilgisi = "✓ Zamanında iade (gecikme ücreti yok)";
        }
    }

    [RelayCommand]
    public async Task YukleAsync()
    {
        YukleniyorMu = true;
        try
        {
            var oncekiId = SeciliKiralama?.Id;
            KiralamaDurumu? durum = SeciliDurumFiltresi switch
            {
                "Beklemede" => KiralamaDurumu.Beklemede,
                "Onaylandı" => KiralamaDurumu.Onaylandi,
                "Kiralandı" => KiralamaDurumu.Kiralandi,
                "İade Edildi" => KiralamaDurumu.IadeEdildi,
                "Reddedildi" => KiralamaDurumu.Reddedildi,
                "İptal Edildi" => KiralamaDurumu.IptalEdildi,
                _ => null
            };
            var sadeceGecikmis = SeciliDurumFiltresi == "Gecikmiş";

            var liste = await _rentalService.TumKiralamalariGetirAsync(durum, sadeceGecikmis, AramaMetni);
            Kiralamalar.Clear();
            foreach (var item in liste)
                Kiralamalar.Add(item);

            SeciliKiralama = oncekiId.HasValue
                ? Kiralamalar.FirstOrDefault(k => k.Id == oncekiId.Value) ?? Kiralamalar.FirstOrDefault()
                : Kiralamalar.FirstOrDefault();
        }
        finally
        {
            YukleniyorMu = false;
        }
    }

    [RelayCommand]
    private async Task OnaylaAsync()
    {
        if (SeciliKiralama is null) return;
        MesajlariTemizle();

        var sonuc = await _rentalService.OnaylaAsync(SeciliKiralama.Id, _personel);
        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        BilgiGoster(sonuc.Mesaj);
        await YukleAsync();
    }

    [RelayCommand]
    private async Task ReddetAsync()
    {
        if (SeciliKiralama is null) return;
        MesajlariTemizle();

        var sonuc = await _rentalService.ReddetAsync(SeciliKiralama.Id, _personel, RedNedeni);
        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        BilgiGoster(sonuc.Mesaj);
        await YukleAsync();
    }

    [RelayCommand]
    private async Task TeslimEtAsync()
    {
        if (SeciliKiralama is null) return;
        MesajlariTemizle();

        if (!int.TryParse(TeslimKilometresiMetni, out var teslimKm))
        {
            HataGoster("Geçerli bir teslim kilometresi giriniz.");
            return;
        }

        var tarih = TeslimTarihi?.DateTime ?? DateTime.Now;
        var sonuc = await _rentalService.TeslimEtAsync(
            SeciliKiralama.Id, _personel, teslimKm, TeslimHasarNotu, tarih);

        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        BilgiGoster(sonuc.Mesaj);
        await YukleAsync();
    }

    [RelayCommand]
    private async Task IadeAlAsync()
    {
        if (SeciliKiralama is null) return;
        MesajlariTemizle();

        if (!int.TryParse(IadeKilometresiMetni, out var iadeKm))
        {
            HataGoster("Geçerli bir iade kilometresi giriniz.");
            return;
        }

        var tarih = IadeTarihi?.DateTime ?? DateTime.Now;
        var sonuc = await _rentalService.IadeAlAsync(
            SeciliKiralama.Id, _personel, iadeKm, IadeHasarNotu, tarih);

        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        BilgiGoster(sonuc.Mesaj);
        await YukleAsync();
    }
}
