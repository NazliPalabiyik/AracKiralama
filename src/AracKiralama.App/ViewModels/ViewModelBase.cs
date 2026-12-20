using CommunityToolkit.Mvvm.ComponentModel;

namespace AracKiralama.App.ViewModels;

public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    private bool _yukleniyorMu;

    [ObservableProperty]
    private string? _hataMesaji;

    [ObservableProperty]
    private string? _bilgiMesaji;

    public bool HataVarMi => !string.IsNullOrWhiteSpace(HataMesaji);
    public bool BilgiVarMi => !string.IsNullOrWhiteSpace(BilgiMesaji);

    partial void OnHataMesajiChanged(string? value) => OnPropertyChanged(nameof(HataVarMi));
    partial void OnBilgiMesajiChanged(string? value) => OnPropertyChanged(nameof(BilgiVarMi));

    protected void HataGoster(string mesaj)
    {
        BilgiMesaji = null;
        HataMesaji = mesaj;
    }

    protected void BilgiGoster(string mesaj)
    {
        HataMesaji = null;
        BilgiMesaji = mesaj;
    }

    protected void MesajlariTemizle()
    {
        HataMesaji = null;
        BilgiMesaji = null;
    }
}
