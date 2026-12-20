# Araç Kiralama Yönetim Sistemi

**Kırklareli Üniversitesi – Yazılım Mühendisliği Bölümü**  
**Görsel Programlama Dersi – Güz 2026 Dönem Projesi**

## Kullanılan Teknolojiler ve Mimari

- **Dil & Platform:** C#, .NET 8 (`net8.0`)
- **Masaüstü Arayüz:** Avalonia UI 11 (`Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Controls.DataGrid`)
- **Mimari Desen:** MVVM (`CommunityToolkit.Mvvm` – `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]` / `ICommand`, Compiled Data Binding)
- **Veritabanı:** SQLite + Entity Framework Core 8 (`Microsoft.EntityFrameworkCore.Sqlite`)
- **Test:** xUnit (`tests/AracKiralama.Tests`)

## Kurulum ve Çalıştırma

```powershell
# Bağımlılıkları yükle
dotnet restore AracKiralama.sln

# Uygulamayı çalıştır
dotnet run --project src/AracKiralama.App/AracKiralama.App.csproj

# Birim testlerini çalıştır
dotnet test AracKiralama.sln
```

> Not: İlk çalıştırmada SQLite veritabanı (`Data/arackiralama.db`) otomatik olarak oluşturulur ve örnek kullanıcılar, araç filosu ve kiralama kayıtları ile doldurulur.

## Hazır Demo Hesapları

| Rol | E-posta | Parola |
| --- | --- | --- |
| **Müşteri** | `musteri@arackiralama.com` | `Musteri123` |
| **Personel** | `personel@arackiralama.com` | `Personel123` |
| **Yönetici** | `yonetici@arackiralama.com` | `Yonetici123` |

## Proje Yapısı

- `src/AracKiralama.App/Models/` — Varlık modelleri (`Kullanici`, `Arac`, `Kiralama`, `KiralamaGecmisi`, `Enums`)
- `src/AracKiralama.App/Data/` — `AppDbContext` ve başlangıç veri üreticisi (`DbSeeder`)
- `src/AracKiralama.App/Services/` — Doğrulama, kimlik doğrulama, filo, kiralama durum makinesi, kullanıcı ve raporlama servisleri
- `src/AracKiralama.App/ViewModels/` — Her rol ve ekran için MVVM ViewModel sınıfları
- `src/AracKiralama.App/Views/` — Avalonia XAML görünümleri (`AuthView`, `CustomerCatalogView`, `CustomerRentalsView`, `StaffRentalsView`, `StaffDailySummaryView`, `AdminFleetView`, `AdminUsersView`, `AdminReportsView`, `HelpView`)
- `tests/AracKiralama.Tests/` — İş kuralları, doğrulama, tarih çakışması ve durum makinesi birim testleri
