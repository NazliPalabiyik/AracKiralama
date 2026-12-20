using System.Collections.ObjectModel;
using AracKiralama.App.Models;
using AracKiralama.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AracKiralama.App.ViewModels;

public partial class StaffDailySummaryViewModel : ViewModelBase
{
    private readonly RentalService _rentalService;

    public ObservableCollection<Kiralama> BugunTeslimEdilenler { get; } = new();
    public ObservableCollection<Kiralama> BugunIadeEdilenler { get; } = new();
    public ObservableCollection<Kiralama> TeslimiBeklenenler { get; } = new();
    public ObservableCollection<Kiralama> IadesiGecikenler { get; } = new();

    [ObservableProperty] private int _teslimEdilenSayisi;
    [ObservableProperty] private int _iadeEdilenSayisi;
    [ObservableProperty] private int _teslimBekleyenSayisi;
    [ObservableProperty] private int _gecikenSayisi;

    public string BugunMetni => DateTime.Today.ToString("dd MMMM yyyy, dddd");

    public StaffDailySummaryViewModel(RentalService rentalService)
    {
        _rentalService = rentalService;
    }

    [RelayCommand]
    public async Task YukleAsync()
    {
        YukleniyorMu = true;
        try
        {
            var ozet = await _rentalService.GunlukOzetGetirAsync();

            BugunTeslimEdilenler.Clear();
            foreach (var k in ozet.BugunTeslimEdilenler) BugunTeslimEdilenler.Add(k);

            BugunIadeEdilenler.Clear();
            foreach (var k in ozet.BugunIadeEdilenler) BugunIadeEdilenler.Add(k);

            TeslimiBeklenenler.Clear();
            foreach (var k in ozet.TeslimiBeklenenler) TeslimiBeklenenler.Add(k);

            IadesiGecikenler.Clear();
            foreach (var k in ozet.IadesiGecikenler) IadesiGecikenler.Add(k);

            TeslimEdilenSayisi = BugunTeslimEdilenler.Count;
            IadeEdilenSayisi = BugunIadeEdilenler.Count;
            TeslimBekleyenSayisi = TeslimiBeklenenler.Count;
            GecikenSayisi = IadesiGecikenler.Count;
        }
        finally
        {
            YukleniyorMu = false;
        }
    }
}
