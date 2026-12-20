using AracKiralama.App.Data;
using AracKiralama.App.Models;
using AracKiralama.App.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AracKiralama.Tests;

public class BusinessRulesTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;
    private readonly AuthService _authService;
    private readonly VehicleService _vehicleService;
    private readonly RentalService _rentalService;
    private readonly UserService _userService;
    private readonly ReportService _reportService;

    public BusinessRulesTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var db = new AppDbContext(_options);
        db.Database.EnsureCreated();

        _authService = new AuthService(_options);
        _vehicleService = new VehicleService(_options);
        _rentalService = new RentalService(_options);
        _userService = new UserService(_options);
        _reportService = new ReportService(_options);
    }

    public void Dispose()
    {
        _connection.Close();
        _connection.Dispose();
    }

    [Fact]
    public void KayitDogrulama_BosAdSoyad_BeklenenHataMesajiniVerir()
    {
        var sonuc = ValidationService.KullaniciKayitDogrula("", "test@example.com", "Test1234", "05321234567");
        Assert.False(sonuc.Basarili);
        Assert.Equal("Ad-soyad alanı boş bırakılamaz.", sonuc.Mesaj);
    }

    [Theory]
    [InlineData("kisA1")]        // < 8 karakter
    [InlineData("kucukharf1")]   // büyük harf yok
    [InlineData("BUYUKHARF1")]   // küçük harf yok
    [InlineData("RakamYokAa")]   // rakam yok
    public void ParolaDogrulama_ZayifParola_BeklenenHataMesajiniVerir(string zayifParola)
    {
        var sonuc = ValidationService.ParolaDogrula(zayifParola);
        Assert.False(sonuc.Basarili);
        Assert.Equal(ValidationService.ParolaHataMesaji, sonuc.Mesaj);
    }

    [Fact]
    public void UcretHesaplama_BitisGunuHaricGunFarkiVeToplamUcretDogru()
    {
        var baslangic = new DateTime(2026, 12, 21);
        var bitis = new DateTime(2026, 12, 24); // 3 gün (21, 22, 23)

        var (gun, toplam) = ValidationService.UcretHesapla(baslangic, bitis, 2000m);

        Assert.Equal(3, gun);
        Assert.Equal(6000m, toplam);
    }

    [Fact]
    public void TarihDogrulama_GecmisBaslangicVeyaGecersizBitis_Engellenir()
    {
        var bugun = new DateTime(2026, 12, 20);

        var gecmis = ValidationService.KiralamaTarihDogrula(bugun.AddDays(-1), bugun.AddDays(2), bugun);
        Assert.False(gecmis.Basarili);

        var esit = ValidationService.KiralamaTarihDogrula(bugun.AddDays(1), bugun.AddDays(1), bugun);
        Assert.False(esit.Basarili);

        var once = ValidationService.KiralamaTarihDogrula(bugun.AddDays(3), bugun.AddDays(2), bugun);
        Assert.False(once.Basarili);
    }

    [Fact]
    public async Task AracEkleme_AyniPlakaVeNegatifUcret_Engellenir()
    {
        var yonetici = new Kullanici { Id = 1, Rol = KullaniciRolu.Yonetici, AdSoyad = "Admin" };

        var negatif = await _vehicleService.EkleAsync(new Arac
        {
            Plaka = "39 TST 001",
            Marka = "Renault",
            Model = "Clio",
            ModelYili = 2024,
            Kategori = "Ekonomi",
            YakitTuru = "Benzin",
            VitesTuru = "Otomatik",
            Kilometre = 1000,
            GunlukUcret = -100
        }, yonetici);
        Assert.False(negatif.Basarili);

        var ilk = await _vehicleService.EkleAsync(new Arac
        {
            Plaka = "39 tst 001",
            Marka = "Renault",
            Model = "Clio",
            ModelYili = 2024,
            Kategori = "Ekonomi",
            YakitTuru = "Benzin",
            VitesTuru = "Otomatik",
            Kilometre = 1000,
            GunlukUcret = 1500
        }, yonetici);
        Assert.True(ilk.Basarili);

        var kopya = await _vehicleService.EkleAsync(new Arac
        {
            Plaka = "39  TST  001",
            Marka = "Fiat",
            Model = "Egea",
            ModelYili = 2024,
            Kategori = "Sedan",
            YakitTuru = "Dizel",
            VitesTuru = "Manuel",
            Kilometre = 5000,
            GunlukUcret = 1400
        }, yonetici);
        Assert.False(kopya.Basarili);
    }

    [Fact]
    public async Task Kiralama_BakimdakiveTarihCakisanArac_Engellenir_OnaydaYenidenKontrolEdilir()
    {
        var musteriRes = await _authService.KayitOlAsync("Test Müşteri", "m1@test.com", "Musteri123", "05321112233");
        Assert.True(musteriRes.Basarili);
        var musteri = musteriRes.Veri!;

        var yoneticiRes = await _userService.KullaniciEkleAsync("Admin", "admin@test.com", "Admin123", "05320000001", KullaniciRolu.Yonetici);
        var personelRes = await _userService.KullaniciEkleAsync("Personel", "pers@test.com", "Personel123", "05320000002", KullaniciRolu.Personel);
        var yonetici = yoneticiRes.Veri!;
        var personel = personelRes.Veri!;

        var bakimdaArac = (await _vehicleService.EkleAsync(new Arac
        {
            Plaka = "39 BKM 111",
            Marka = "VW",
            Model = "Golf",
            ModelYili = 2024,
            Kategori = "Hatchback",
            YakitTuru = "Benzin",
            VitesTuru = "Otomatik",
            Kilometre = 20000,
            GunlukUcret = 2000m,
            Durum = AracDurumu.Bakimda
        }, yonetici)).Veri!;

        var bugun = new DateTime(2026, 12, 20);
        var bakimTalep = await _rentalService.TalepOlusturAsync(musteri.Id, bakimdaArac.Id, bugun.AddDays(1), bugun.AddDays(3), null, bugun);
        Assert.False(bakimTalep.Basarili);
        Assert.Equal(ValidationService.AracMusaitDegilMesaji, bakimTalep.Mesaj);

        var musaitArac = (await _vehicleService.EkleAsync(new Arac
        {
            Plaka = "39 MST 222",
            Marka = "Toyota",
            Model = "Corolla",
            ModelYili = 2025,
            Kategori = "Sedan",
            YakitTuru = "Hibrit",
            VitesTuru = "Otomatik",
            Kilometre = 15000,
            GunlukUcret = 2500m,
            Durum = AracDurumu.Musait
        }, yonetici)).Veri!;

        // İki çakışan talep oluştur (ikisi de Beklemede iken mümkün)
        var talep1 = (await _rentalService.TalepOlusturAsync(musteri.Id, musaitArac.Id, bugun.AddDays(2), bugun.AddDays(5), null, bugun)).Veri!;
        var talep2 = (await _rentalService.TalepOlusturAsync(musteri.Id, musaitArac.Id, bugun.AddDays(4), bugun.AddDays(7), null, bugun)).Veri!;

        // Talep 1 onaylanır
        var onay1 = await _rentalService.OnaylaAsync(talep1.Id, personel, bugun);
        Assert.True(onay1.Basarili);

        // Talep 2 onaylanmaya çalışıldığında müsaitlik yeniden kontrol edilip engellenmelidir!
        var onay2 = await _rentalService.OnaylaAsync(talep2.Id, personel, bugun);
        Assert.False(onay2.Basarili);
        Assert.Equal(ValidationService.AracMusaitDegilMesaji, onay2.Mesaj);

        // Bitiş günü hariç olduğu için 5..7 aralığı çakışmaz ve kabul edilir
        var talep3 = await _rentalService.TalepOlusturAsync(musteri.Id, musaitArac.Id, bugun.AddDays(5), bugun.AddDays(7), null, bugun);
        Assert.True(talep3.Basarili);
    }

    [Fact]
    public async Task DurumTakibi_GecersizGecislerVeIadeKmKontrolu_Calisir()
    {
        var musteri = (await _authService.KayitOlAsync("Ali Veli", "ali@test.com", "Musteri123", "05351112233")).Veri!;
        var yonetici = (await _userService.KullaniciEkleAsync("Admin", "adm@test.com", "Admin123", "05320000010", KullaniciRolu.Yonetici)).Veri!;
        var personel = (await _userService.KullaniciEkleAsync("Pers", "prs@test.com", "Personel123", "05320000011", KullaniciRolu.Personel)).Veri!;

        var arac = (await _vehicleService.EkleAsync(new Arac
        {
            Plaka = "39 AKF 555",
            Marka = "Hyundai",
            Model = "Tucson",
            ModelYili = 2024,
            Kategori = "SUV",
            YakitTuru = "Dizel",
            VitesTuru = "Otomatik",
            Kilometre = 30000,
            GunlukUcret = 3000m,
            Durum = AracDurumu.Musait
        }, yonetici)).Veri!;

        var bugun = new DateTime(2026, 12, 20);
        var talep = (await _rentalService.TalepOlusturAsync(musteri.Id, arac.Id, bugun, bugun.AddDays(2), null, bugun)).Veri!;

        // Beklemede -> Kiralandi (onaylamadan teslim) engellenmeli
        var gecersizTeslim = await _rentalService.TeslimEtAsync(talep.Id, personel, 30000, "Yok", bugun);
        Assert.False(gecersizTeslim.Basarili);

        // Onayla
        Assert.True((await _rentalService.OnaylaAsync(talep.Id, personel, bugun)).Basarili);

        // Onaylandıktan sonra müşteri iptal edememeli
        Assert.False((await _rentalService.MusteriIptalEtAsync(talep.Id, musteri.Id)).Basarili);

        // Teslim et
        Assert.True((await _rentalService.TeslimEtAsync(talep.Id, personel, 30100, "Hasarsız", bugun)).Basarili);

        // İade km teslim km'sinden düşük olamaz
        var dusukKmIade = await _rentalService.IadeAlAsync(talep.Id, personel, 30050, "Yok", bugun.AddDays(2));
        Assert.False(dusukKmIade.Basarili);

        // 1 gün gecikmeli geçerli iade
        var gecerliIade = await _rentalService.IadeAlAsync(talep.Id, personel, 30600, "Temiz", bugun.AddDays(3));
        Assert.True(gecerliIade.Basarili);

        // Rapor gelir kontrolü (2 gün * 3000 + 1 gün gecikme * 3000 = 9000 ₺)
        var rapor = await _reportService.RaporOlusturAsync(RaporDonemi.TumZamanlar, bugun.AddDays(3));
        Assert.Equal(1, rapor.TamamlananKiralamaSayisi);
        Assert.Equal(9000m, rapor.TamamlananToplamGelir);
        Assert.Equal(3000m, rapor.ToplamGecikmeGeliri);
    }
}
