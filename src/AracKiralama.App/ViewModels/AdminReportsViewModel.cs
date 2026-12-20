using System.Collections.ObjectModel;
using AracKiralama.App.Models;
using AracKiralama.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralama.App.ViewModels;

public record DonemSecenek(RaporDonemi Donem, string Etiket);

public partial class AdminReportsViewModel : ViewModelBase
{
    private readonly ReportService _reportService;

    public ObservableCollection<DonemSecenek> DonemSecenekleri { get; } = new(
    [
        new DonemSecenek(RaporDonemi.Gunluk, "Günlük (Bugün)"),
        new DonemSecenek(RaporDonemi.Haftalik, "Haftalık (Son 7 Gün)"),
        new DonemSecenek(RaporDonemi.Aylik, "Aylık (Son 30 Gün)"),
        new DonemSecenek(RaporDonemi.TumZamanlar, "Tüm Zamanlar")
    ]);

    [ObservableProperty] private DonemSecenek _seciliDonem;
    [ObservableProperty] private RaporOzeti? _ozet;

    public ObservableCollection<AracIstatistikItem> EnCokKiralananAraclar { get; } = new();
    public ObservableCollection<KategoriIstatistikItem> EnCokKiralananKategoriler { get; } = new();
    public ObservableCollection<Kiralama> GecikmisIadeler { get; } = new();

    public AdminReportsViewModel(ReportService reportService)
    {
        _reportService = reportService;
        _seciliDonem = DonemSecenekleri[2]; // Varsayılan: Aylık
    }

    partial void OnSeciliDonemChanged(DonemSecenek value) => _ = YukleAsync();

    [RelayCommand]
    public async Task YukleAsync()
    {
        YukleniyorMu = true;
        try
        {
            var rapor = await _reportService.RaporOlusturAsync(SeciliDonem.Donem);
            Ozet = rapor;

            EnCokKiralananAraclar.Clear();
            foreach (var item in rapor.EnCokKiralananAraclar)
                EnCokKiralananAraclar.Add(item);

            EnCokKiralananKategoriler.Clear();
            foreach (var item in rapor.EnCokKiralananKategoriler)
                EnCokKiralananKategoriler.Add(item);

            GecikmisIadeler.Clear();
            foreach (var item in rapor.GecikmisIadeler)
                GecikmisIadeler.Add(item);
        }
        finally
        {
            YukleniyorMu = false;
        }
    }
}
