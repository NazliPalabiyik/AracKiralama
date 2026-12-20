using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using AracKiralama.App.ViewModels;

namespace AracKiralama.App.Views;

public partial class AdminFleetView : UserControl
{
    public AdminFleetView()
    {
        InitializeComponent();
    }

    private async void OnSelectPhotoClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null || DataContext is not AdminFleetViewModel vm)
            return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Araç Fotoğrafı Seç",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Resim Dosyaları")
                {
                    Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp"]
                }
            ]
        });

        if (files.Count > 0)
        {
            var localPath = files[0].TryGetLocalPath();
            if (!string.IsNullOrWhiteSpace(localPath))
                vm.OzelFotografSecildi(localPath);
        }
    }
}
