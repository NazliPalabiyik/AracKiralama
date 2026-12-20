using AracKiralama.App.Models;

namespace AracKiralama.App.ViewModels;

public class HelpViewModel : ViewModelBase
{
    public string AktifRolAdi { get; }

    public HelpViewModel(KullaniciRolu rol)
    {
        AktifRolAdi = rol.ToDisplayName();
    }
}
