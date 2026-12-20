using System.Collections.ObjectModel;
using AracKiralama.App.Models;
using AracKiralama.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralama.App.ViewModels;

public record FotografSecenek(string Etiket, string Yol);

public partial class AdminFleetViewModel : ViewModelBase
{
    private readonly VehicleService _vehicleService;
    private readonly Kullanici _yonetici;

    public ObservableCollection<Arac> Araclar { get; } = new();
    public ObservableCollection<string> Kategoriler { get; } = new(VehicleService.Kategoriler);
    public ObservableCollection<string> YakitTurleri { get; } = new(VehicleService.YakitTurleri);
    public ObservableCollection<string> VitesTurleri { get; } = new(VehicleService.VitesTurleri);
    public ObservableCollection<AracDurumu> DurumSecenekleri { get; } = new([AracDurumu.Musait, AracDurumu.Bakimda, AracDurumu.Pasif]);
    public ObservableCollection<FotografSecenek> HazirFotograflar { get; } = new(
        VehicleService.HazirFotograflar.Select(x => new FotografSecenek(x.Etiket, x.Yol)));

    [ObservableProperty] private string _aramaMetni = string.Empty;
    [ObservableProperty] private Arac? _seciliArac;
    [ObservableProperty] private bool _duzenlemeModuMu;

    // Araç Form Alanları
    [ObservableProperty] private int _formId;
    [ObservableProperty] private string _formPlaka = string.Empty;
    [ObservableProperty] private string _formMarka = string.Empty;
    [ObservableProperty] private string _formModel = string.Empty;
    [ObservableProperty] private string _formModelYili = DateTime.Now.Year.ToString();
    [ObservableProperty] private string _formKategori = "Sedan";
    [ObservableProperty] private string _formYakitTuru = "Benzin";
    [ObservableProperty] private string _formVitesTuru = "Otomatik";
    [ObservableProperty] private string _formKilometre = "0";
    [ObservableProperty] private string _formGunlukUcret = "1500";
    [ObservableProperty] private AracDurumu _formDurum = AracDurumu.Musait;
    [ObservableProperty] private string _formFotografYolu = "avares://AracKiralama.App/Assets/Cars/sedan.png";
    [ObservableProperty] private FotografSecenek? _seciliHazirFotograf;
    [ObservableProperty] private string _formAciklama = string.Empty;

    // Silme Onay Modalı
    [ObservableProperty] private Arac? _silmeOnayBekleyen;

    public bool SilmeOnayAcikMi => SilmeOnayBekleyen is not null;
    public string FormBaslik => DuzenlemeModuMu ? $"Araç Düzenle ({FormPlaka})" : "Yeni Araç Ekle";
    public string KaydetButonMetni => DuzenlemeModuMu ? "Değişiklikleri Kaydet" : "Aracı Filoya Ekle";

    public AdminFleetViewModel(VehicleService vehicleService, Kullanici yonetici)
    {
        _vehicleService = vehicleService;
        _yonetici = yonetici;
        _seciliHazirFotograf = HazirFotograflar.FirstOrDefault();
    }

    partial void OnAramaMetniChanged(string value) => _ = YukleAsync();
    partial void OnSilmeOnayBekleyenChanged(Arac? value) => OnPropertyChanged(nameof(SilmeOnayAcikMi));

    partial void OnDuzenlemeModuMuChanged(bool value)
    {
        OnPropertyChanged(nameof(FormBaslik));
        OnPropertyChanged(nameof(KaydetButonMetni));
    }

    partial void OnFormPlakaChanged(string value) => OnPropertyChanged(nameof(FormBaslik));

    partial void OnSeciliHazirFotografChanged(FotografSecenek? value)
    {
        if (value is not null)
            FormFotografYolu = value.Yol;
    }

    partial void OnSeciliAracChanged(Arac? value)
    {
        if (value is null) return;
        DuzenlemeIcinDoldur(value);
    }

    [RelayCommand]
    public async Task YukleAsync()
    {
        YukleniyorMu = true;
        try
        {
            var liste = await _vehicleService.ListeleAsync(new AracFiltre { AramaMetni = AramaMetni });
            Araclar.Clear();
            foreach (var arac in liste)
                Araclar.Add(arac);
        }
        finally
        {
            YukleniyorMu = false;
        }
    }

    [RelayCommand]
    private void YeniAracFormuAc()
    {
        MesajlariTemizle();
        SeciliArac = null;
        DuzenlemeModuMu = false;
        FormId = 0;
        FormPlaka = string.Empty;
        FormMarka = string.Empty;
        FormModel = string.Empty;
        FormModelYili = DateTime.Now.Year.ToString();
        FormKategori = "Sedan";
        FormYakitTuru = "Benzin";
        FormVitesTuru = "Otomatik";
        FormKilometre = "0";
        FormGunlukUcret = "1500";
        FormDurum = AracDurumu.Musait;
        FormFotografYolu = "avares://AracKiralama.App/Assets/Cars/sedan.png";
        SeciliHazirFotograf = HazirFotograflar.FirstOrDefault();
        FormAciklama = string.Empty;
    }

    private void DuzenlemeIcinDoldur(Arac arac)
    {
        DuzenlemeModuMu = true;
        FormId = arac.Id;
        FormPlaka = arac.Plaka;
        FormMarka = arac.Marka;
        FormModel = arac.Model;
        FormModelYili = arac.ModelYili.ToString();
        FormKategori = arac.Kategori;
        FormYakitTuru = arac.YakitTuru;
        FormVitesTuru = arac.VitesTuru;
        FormKilometre = arac.Kilometre.ToString();
        FormGunlukUcret = arac.GunlukUcret.ToString("0.##");
        FormDurum = arac.Durum;
        FormFotografYolu = arac.FotografYolu;
        SeciliHazirFotograf = HazirFotograflar.FirstOrDefault(x => x.Yol == arac.FotografYolu);
        FormAciklama = arac.Aciklama ?? string.Empty;
    }

    public void OzelFotografSecildi(string dosyaYolu)
    {
        if (string.IsNullOrWhiteSpace(dosyaYolu) || !File.Exists(dosyaYolu))
            return;

        try
        {
            var hedefKlasor = Path.Combine(AppContext.BaseDirectory, "Data", "VehiclePhotos");
            Directory.CreateDirectory(hedefKlasor);
            var ext = Path.GetExtension(dosyaYolu);
            var yeniAd = $"car_{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid():N}{ext}";
            var hedefYol = Path.Combine(hedefKlasor, yeniAd);
            File.Copy(dosyaYolu, hedefYol, overwrite: true);
            FormFotografYolu = hedefYol;
            BilgiGoster("Araç fotoğrafı seçildi.");
        }
        catch (Exception ex)
        {
            HataGoster($"Fotoğraf yüklenirken hata oluştu: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task KaydetAsync()
    {
        MesajlariTemizle();

        if (!int.TryParse(FormModelYili, out var modelYili))
        {
            HataGoster("Geçerli bir model yılı giriniz.");
            return;
        }

        if (!int.TryParse(FormKilometre, out var kilometre))
        {
            HataGoster("Geçerli bir kilometre değeri giriniz.");
            return;
        }

        if (!decimal.TryParse(FormGunlukUcret.Replace(',', '.'), System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var gunlukUcret))
        {
            HataGoster("Geçerli bir günlük ücret giriniz.");
            return;
        }

        var model = new Arac
        {
            Id = FormId,
            Plaka = FormPlaka,
            Marka = FormMarka,
            Model = FormModel,
            ModelYili = modelYili,
            Kategori = FormKategori,
            YakitTuru = FormYakitTuru,
            VitesTuru = FormVitesTuru,
            Kilometre = kilometre,
            GunlukUcret = gunlukUcret,
            Durum = FormDurum,
            FotografYolu = FormFotografYolu,
            Aciklama = FormAciklama
        };

        var sonuc = DuzenlemeModuMu
            ? await _vehicleService.GuncelleAsync(model, _yonetici)
            : await _vehicleService.EkleAsync(model, _yonetici);

        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        BilgiGoster(sonuc.Mesaj);
        await YukleAsync();
        if (!DuzenlemeModuMu)
            YeniAracFormuAc();
    }

    [RelayCommand]
    private async Task BakimDurumuGuncelleAsync(string? hedefDurum)
    {
        if (SeciliArac is null || string.IsNullOrWhiteSpace(hedefDurum)) return;
        MesajlariTemizle();

        if (!Enum.TryParse<AracDurumu>(hedefDurum, out var yeniDurum))
            return;

        var sonuc = await _vehicleService.DurumDegistirAsync(SeciliArac.Id, yeniDurum, _yonetici);
        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        BilgiGoster(sonuc.Mesaj);
        FormDurum = yeniDurum;
        await YukleAsync();
    }

    [RelayCommand]
    private void SilOnayAc()
    {
        if (SeciliArac is null) return;
        SilmeOnayBekleyen = SeciliArac;
    }

    [RelayCommand]
    private void SilVazgec() => SilmeOnayBekleyen = null;

    [RelayCommand]
    private async Task SilOnaylaAsync()
    {
        if (SilmeOnayBekleyen is null) return;
        var id = SilmeOnayBekleyen.Id;
        SilmeOnayBekleyen = null;

        var sonuc = await _vehicleService.SilAsync(id, _yonetici);
        if (!sonuc.Basarili)
        {
            HataGoster(sonuc.Mesaj);
            return;
        }

        BilgiGoster(sonuc.Mesaj);
        YeniAracFormuAc();
        await YukleAsync();
    }
}
