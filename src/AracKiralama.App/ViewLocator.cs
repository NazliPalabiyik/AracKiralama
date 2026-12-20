using Avalonia.Controls;
using Avalonia.Controls.Templates;
using AracKiralama.App.ViewModels;

namespace AracKiralama.App;

public class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        if (param is null)
            return null;

        var name = param.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
        var type = Type.GetType(name);

        if (type is not null)
        {
            var control = (Control)Activator.CreateInstance(type)!;
            control.DataContext = param;
            return control;
        }

        return new TextBlock { Text = "Görünüm bulunamadı: " + name };
    }

    public bool Match(object? data) => data is ViewModelBase;
}
