using System.Collections.ObjectModel;
using AracKiralama.App.Models;
using AracKiralama.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralama.App.ViewModels;

public partial class CustomerCatalogViewModel : ViewModelBase
{
    private readonly VehicleService _vehicleService;
    private readonly RentalService _rentalService;
    private readonly Kullanici _musteri;
    private readonly Action _onGoToRentals;

    public ObservableCollection<Arac> Araclar { get; } = new();
    public ObservableCollection<string> Markalar { get; } = new(["Tümü"]);
    public ObservableCollection<string> Modeller { get; } = new(["Tümü"]);
    public ObservableCollection<string> Kategoriler { get; } = new(["Tümü", .. VehicleService.Kategoriler]);
    public ObservableCollection<string> YakitTurleri { get; } = new(["Tümü", .. VehicleService.YakitTurleri]);
    public ObservableCollection<string> VitesTurleri { get; } = new(["Tümü", .. VehicleService.VitesTurleri]);

    // Filtre Alanları
    [ObservableProperty] private string _aramaMetni = string.Empty;
    [ObservableProperty] private string _seciliMarka = "Tümü";
    [ObservableProperty] private string _seciliModel = "Tümü";
    [ObservableProperty] private string _seciliKategori = "Tümü";
    [ObservableProperty] private string _seciliYakit = "Tümü";
    [ObservableProperty] private string _seciliVites = "Tümü";
    [ObservableProperty] private string _minUcretMetni = string.Empty;
    [ObservableProperty] private string _maxUcretMetni = string.Empty;
    [ObservableProperty] private bool _sadeceMusait;

    [ObservableProperty] private int _sonucSayisi;

    // Detay ve Kiralama Talebi Paneli
    [ObservableProperty] private Arac? _seciliArac;
    [ObservableProperty] private bool _detayAcikMi;
    [ObservableProperty] private DateTimeOffset? _baslangicTarihi = new DateTimeOffset(DateTime.Today.AddDays(1));
    [ObservableProperty] private DateTimeOffset? _bitisTarihi = new DateTimeOffset(DateTime.Today.AddDays(4));
    [ObservableProperty] private string _musteriNotu = string.Empty;
    [ObservableProperty] private int _hesaplananGunSayisi;
    [ObservableProperty] private decimal _hesaplananToplamUcret;
    [ObservableProperty] private string? _talepHataMesaji;
    [ObservableProperty] private bool _tarihlerGecerliMi;

    public bool TalepHataVarMi => !string.IsNullOrWhiteSpace(TalepHataMesaji);
    public string HesaplananUcretMetni => $"{HesaplananToplamUcret:N0} ₺";
    public bool SonucYokMu => SonucSayisi == 0 && !YukleniyorMu;

    public CustomerCatalogViewModel(
        VehicleService vehicleService,
        RentalService rentalService,
        Kullanici musteri,
        Action onGoToRentals)
    {
        _vehicleService = vehicleService;
        _rentalService = rentalService;
        _musteri = musteri;
        _onGoToRentals = onGoToRentals;
    }

    partial void OnTalepHataMesajiChanged(string? value) => OnPropertyChanged(nameof(TalepHataVarMi));
    partial void OnHesaplananToplamUcretChanged(decimal value) => OnPropertyChanged(nameof(HesaplananUcretMetni));
    partial void OnSonucSayisiChanged(int value) => OnPropertyChanged(nameof(SonucYokMu));

    partial void OnAramaMetniChanged(string value) => _ = FiltreleAsync();
    partial void OnSeciliMarkaChanged(string value) => _ = MarkaDegistiAsync();
    partial void OnSeciliModelChanged(string value) => _ = FiltreleAsync();
    partial void OnSeciliKategoriChanged(string value) => _ = FiltreleAsync();
    partial void OnSeciliYakitChanged(string value) => _ = FiltreleAsync();
    partial void OnSeciliVitesChanged(string value) => _ = FiltreleAsync();
    partial void OnSadeceMusaitChanged(bool value) => _ = FiltreleAsync();

    partial void OnBaslangicTarihiChanged(DateTimeOffset? value) => UcretVeTarihGuncelle();
    partial void OnBitisTarihiChanged(DateTimeOffset? value) => UcretVeTarihGuncelle();

    public async Task YukleAsync()
    {
        YukleniyorMu = true;
        try
        {
            var tumAraclar = await _vehicleService.ListeleAsync();

            var oncekiMarka = string.IsNullOrWhiteSpace(SeciliMarka) ? "Tümü" : SeciliMarka;
            Markalar.Clear();
            Markalar.Add("Tümü");
            foreach (var marka in tumAraclar.Select(a => a.Marka).Distinct().OrderBy(x => x))
                Markalar.Add(marka);
            SeciliMarka = Markalar.Contains(oncekiMarka) ? oncekiMarka : "Tümü";

            ModelleriGuncelle(tumAraclar);
            await FiltreleAsync();
        }
        finally
        {
            YukleniyorMu = false;
            OnPropertyChanged(nameof(SonucYokMu));
        }
    }

    private async Task MarkaDegistiAsync()
    {
        var tumAraclar = await _vehicleService.ListeleAsync();
        ModelleriGuncelle(tumAraclar);
        await FiltreleAsync();
    }

    private void ModelleriGuncelle(List<Arac> tumAraclar)
    {
        var mevcutSecim = SeciliModel;
        Modeller.Clear();
        Modeller.Add("Tümü");

        var ilgili = SeciliMarka == "Tümü"
            ? tumAraclar
            : tumAraclar.Where(a => a.Marka == SeciliMarka);

        foreach (var model in ilgili.Select(a => a.Model).Distinct().OrderBy(x => x))
            Modeller.Add(model);

        SeciliModel = Modeller.Contains(mevcutSecim) ? mevcutSecim : "Tümü";
    }

    [RelayCommand]
    private async Task FiltreleAsync()
    {
        decimal? minUcret = decimal.TryParse(MinUcretMetni, out var min) ? min : null;
        decimal? maxUcret = decimal.TryParse(MaxUcretMetni, out var max) ? max : null;

        var filtre = new AracFiltre
        {
            AramaMetni = AramaMetni,
            Marka = SeciliMarka,
            Model = SeciliModel,
            Kategori = SeciliKategori,
            YakitTuru = SeciliYakit,
            VitesTuru = SeciliVites,
            MinUcret = minUcret,
            MaxUcret = maxUcret,
            SadeceMusait = SadeceMusait
        };

        var sonuc = await _vehicleService.ListeleAsync(filtre);
        Araclar.Clear();
        foreach (var arac in sonuc)
            Araclar.Add(arac);

        SonucSayisi = Araclar.Count;
    }

    [RelayCommand]
    private async Task FiltreleriTemizleAsync()
    {
        AramaMetni = string.Empty;
        SeciliMarka = "Tümü";
        SeciliModel = "Tümü";
        SeciliKategori = "Tümü";
        SeciliYakit = "Tümü";
        SeciliVites = "Tümü";
        MinUcretMetni = string.Empty;
        MaxUcretMetni = string.Empty;
        SadeceMusait = false;
        await FiltreleAsync();
    }

    [RelayCommand]
    private void DetayAc(Arac? arac)
    {
        if (arac is null) return;
        MesajlariTemizle();
        SeciliArac = arac;
        BaslangicTarihi = new DateTimeOffset(DateTime.Today.AddDays(1));
        BitisTarihi = new DateTimeOffset(DateTime.Today.AddDays(4));
        MusteriNotu = string.Empty;
        TalepHataMesaji = null;
        DetayAcikMi = true;
        UcretVeTarihGuncelle();
    }

    [RelayCommand]
    private void DetayKapat()
    {
        DetayAcikMi = false;
        TalepHataMesaji = null;
    }

    private void UcretVeTarihGuncelle()
    {
        if (SeciliArac is null || !BaslangicTarihi.HasValue || !BitisTarihi.HasValue)
        {
            HesaplananGunSayisi = 0;
            HesaplananToplamUcret = 0;
            TarihlerGecerliMi = false;
            return;
        }

        if (!SeciliArac.KiralanabilirMi)
        {
            HesaplananGunSayisi = 0;
            HesaplananToplamUcret = 0;
            TarihlerGecerliMi = false;
            TalepHataMesaji = $"Bu araç şu anda '{SeciliArac.DurumMetni}' durumunda olduğu için kiralanamaz.";
            return;
        }

        var baslangic = BaslangicTarihi.Value.Date;
        var bitis = BitisTarihi.Value.Date;
        var dogrulama = ValidationService.KiralamaTarihDogrula(baslangic, bitis);

        if (!dogrulama.Basarili)
        {
            HesaplananGunSayisi = 0;
            HesaplananToplamUcret = 0;
            TarihlerGecerliMi = false;
            TalepHataMesaji = dogrulama.Mesaj;
            return;
        }

        var (gun, ucret) = ValidationService.UcretHesapla(baslangic, bitis, SeciliArac.GunlukUcret);
        HesaplananGunSayisi = gun;
        HesaplananToplamUcret = ucret;
        TarihlerGecerliMi = true;
        TalepHataMesaji = null;
    }

    [RelayCommand]
    private async Task TalepOlusturAsync()
    {
        if (SeciliArac is null || !BaslangicTarihi.HasValue || !BitisTarihi.HasValue)
            return;

        TalepHataMesaji = null;
        var sonuc = await _rentalService.TalepOlusturAsync(
            _musteri.Id,
            SeciliArac.Id,
            BaslangicTarihi.Value.Date,
            BitisTarihi.Value.Date,
            MusteriNotu);

        if (!sonuc.Basarili)
        {
            TalepHataMesaji = sonuc.Mesaj;
            return;
        }

        DetayAcikMi = false;
        BilgiGoster(sonuc.Mesaj);
    }

    [RelayCommand]
    private void KiralamalarimaGit() => _onGoToRentals();
}
