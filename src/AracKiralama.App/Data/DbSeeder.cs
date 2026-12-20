using AracKiralama.App.Models;
using AracKiralama.App.Services;
using Microsoft.EntityFrameworkCore;

namespace AracKiralama.App.Data;

public static class DatabaseHelper
{
    public static string GetDefaultDatabasePath()
    {
        var dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(dataDir);
        return Path.Combine(dataDir, "arackiralama.db");
    }

    public static DbContextOptions<AppDbContext> CreateOptions(string? dbPath = null)
    {
        var path = dbPath ?? GetDefaultDatabasePath();
        var builder = new DbContextOptionsBuilder<AppDbContext>();
        builder.UseSqlite($"Data Source={path}");
        return builder.Options;
    }

    public static void InitializeAndSeed(DbContextOptions<AppDbContext> options)
    {
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        if (db.Kullanicilar.Any())
            return;

        // 1. Örnek Kullanıcılar (Yönetici, Personel, Müşteriler)
        var yonetici = new Kullanici
        {
            AdSoyad = "Ahmet Yılmaz",
            Eposta = "yonetici@arackiralama.com",
            ParolaHash = PasswordHasher.Hash("Yonetici123"),
            Telefon = "0532 100 20 30",
            Rol = KullaniciRolu.Yonetici,
            AktifMi = true,
            OlusturmaTarihi = DateTime.Now.AddDays(-60)
        };

        var personel1 = new Kullanici
        {
            AdSoyad = "Elif Kaya",
            Eposta = "personel@arackiralama.com",
            ParolaHash = PasswordHasher.Hash("Personel123"),
            Telefon = "0533 200 30 40",
            Rol = KullaniciRolu.Personel,
            AktifMi = true,
            OlusturmaTarihi = DateTime.Now.AddDays(-45)
        };

        var personel2 = new Kullanici
        {
            AdSoyad = "Murat Demir",
            Eposta = "murat.personel@arackiralama.com",
            ParolaHash = PasswordHasher.Hash("Personel123"),
            Telefon = "0534 210 31 41",
            Rol = KullaniciRolu.Personel,
            AktifMi = true,
            OlusturmaTarihi = DateTime.Now.AddDays(-30)
        };

        var musteri1 = new Kullanici
        {
            AdSoyad = "Zeynep Arslan",
            Eposta = "musteri@arackiralama.com",
            ParolaHash = PasswordHasher.Hash("Musteri123"),
            Telefon = "0535 300 40 50",
            Rol = KullaniciRolu.Musteri,
            AktifMi = true,
            OlusturmaTarihi = DateTime.Now.AddDays(-25)
        };

        var musteri2 = new Kullanici
        {
            AdSoyad = "Caner Öztürk",
            Eposta = "caner.ozturk@example.com",
            ParolaHash = PasswordHasher.Hash("Musteri123"),
            Telefon = "0536 400 50 60",
            Rol = KullaniciRolu.Musteri,
            AktifMi = true,
            OlusturmaTarihi = DateTime.Now.AddDays(-20)
        };

        var musteri3 = new Kullanici
        {
            AdSoyad = "Selin Aydın",
            Eposta = "selin.aydin@example.com",
            ParolaHash = PasswordHasher.Hash("Musteri123"),
            Telefon = "0537 500 60 70",
            Rol = KullaniciRolu.Musteri,
            AktifMi = true,
            OlusturmaTarihi = DateTime.Now.AddDays(-12)
        };

        db.Kullanicilar.AddRange(yonetici, personel1, personel2, musteri1, musteri2, musteri3);
        db.SaveChanges();

        // 2. Örnek Araç Filosu
        var araclar = new List<Arac>
        {
            new()
            {
                Plaka = "39 ABC 101",
                Marka = "Renault",
                Model = "Clio",
                ModelYili = 2024,
                Kategori = "Ekonomi",
                YakitTuru = "Benzin",
                VitesTuru = "Otomatik",
                Kilometre = 24500,
                GunlukUcret = 1450m,
                FotografYolu = "avares://AracKiralama.App/Assets/Cars/hatchback.png",
                Durum = AracDurumu.Musait,
                Aciklama = "Şehir içi kullanım için ekonomik, düşük yakıt tüketimli ve park sensörlü hatchback."
            },
            new()
            {
                Plaka = "34 KLM 204",
                Marka = "Toyota",
                Model = "Corolla",
                ModelYili = 2025,
                Kategori = "Sedan",
                YakitTuru = "Hibrit",
                VitesTuru = "Otomatik",
                Kilometre = 18200,
                GunlukUcret = 2100m,
                FotografYolu = "avares://AracKiralama.App/Assets/Cars/sedan.png",
                Durum = AracDurumu.Musait,
                Aciklama = "Hibrit motoruyla sessiz ve tasarruflu, geniş bagaj hacmine sahip konforlu sedan."
            },
            new()
            {
                Plaka = "39 SUV 305",
                Marka = "Hyundai",
                Model = "Tucson",
                ModelYili = 2024,
                Kategori = "SUV",
                YakitTuru = "Dizel",
                VitesTuru = "Otomatik",
                Kilometre = 31400,
                GunlukUcret = 2950m,
                FotografYolu = "avares://AracKiralama.App/Assets/Cars/suv.png",
                Durum = AracDurumu.Musait,
                Aciklama = "Uzun yol ve aile seyahatleri için yüksek sürüş konforu sunan donanımlı SUV."
            },
            new()
            {
                Plaka = "34 ELK 408",
                Marka = "TOGG",
                Model = "T10X V2",
                ModelYili = 2025,
                Kategori = "SUV",
                YakitTuru = "Elektrik",
                VitesTuru = "Otomatik",
                Kilometre = 9800,
                GunlukUcret = 3400m,
                FotografYolu = "avares://AracKiralama.App/Assets/Cars/electric.png",
                Durum = AracDurumu.Musait,
                Aciklama = "Tam elektrikli, 523 km menzilli, akıllı sürüş destek sistemlerine sahip yerli SUV."
            },
            new()
            {
                Plaka = "39 LUX 512",
                Marka = "BMW",
                Model = "320i M Sport",
                ModelYili = 2025,
                Kategori = "Lüks",
                YakitTuru = "Benzin",
                VitesTuru = "Otomatik",
                Kilometre = 12600,
                GunlukUcret = 4600m,
                FotografYolu = "avares://AracKiralama.App/Assets/Cars/luxury.png",
                Durum = AracDurumu.Musait,
                Aciklama = "Üst segment iş seyahatleri ve özel günler için sportif ve prestijli sedan."
            },
            new()
            {
                Plaka = "39 EKO 615",
                Marka = "Fiat",
                Model = "Egea",
                ModelYili = 2023,
                Kategori = "Ekonomi",
                YakitTuru = "Dizel",
                VitesTuru = "Manuel",
                Kilometre = 54300,
                GunlukUcret = 1250m,
                FotografYolu = "avares://AracKiralama.App/Assets/Cars/sedan.png",
                Durum = AracDurumu.Musait,
                Aciklama = "Uzun yolda düşük dizel tüketimi ve geniş iç hacim sunan ekonomik sedan."
            },
            new()
            {
                Plaka = "34 TIC 720",
                Marka = "Ford",
                Model = "Tourneo Courier",
                ModelYili = 2024,
                Kategori = "Ticari",
                YakitTuru = "Dizel",
                VitesTuru = "Manuel",
                Kilometre = 41200,
                GunlukUcret = 1750m,
                FotografYolu = "avares://AracKiralama.App/Assets/Cars/van.png",
                Durum = AracDurumu.Musait,
                Aciklama = "Geniş yükleme alanı ve ergonomik kabin ile ticari ve kalabalık aile kullanımı için ideal."
            },
            new()
            {
                Plaka = "39 BKM 825",
                Marka = "Volkswagen",
                Model = "Golf",
                ModelYili = 2023,
                Kategori = "Hatchback",
                YakitTuru = "Benzin",
                VitesTuru = "Otomatik",
                Kilometre = 47800,
                GunlukUcret = 2250m,
                FotografYolu = "avares://AracKiralama.App/Assets/Cars/hatchback.png",
                Durum = AracDurumu.Bakimda,
                Aciklama = "Periyodik 45.000 km bakımında olduğu için geçici olarak kiralanamaz."
            },
            new()
            {
                Plaka = "39 PSF 930",
                Marka = "Opel",
                Model = "Corsa",
                ModelYili = 2021,
                Kategori = "Ekonomi",
                YakitTuru = "Benzin",
                VitesTuru = "Manuel",
                Kilometre = 88400,
                GunlukUcret = 1150m,
                FotografYolu = "avares://AracKiralama.App/Assets/Cars/hatchback.png",
                Durum = AracDurumu.Pasif,
                Aciklama = "Filodan satış planı nedeniyle pasifleştirilmiş araç."
            }
        };

        db.Araclar.AddRange(araclar);
        db.SaveChanges();

        var today = DateTime.Today;

        // 3. Örnek Kiralama Kayıtları (Her durum + gecikmiş + günlük özet + rapor verileri)
        var kiralamalar = new List<Kiralama>
        {
            // Tamamlanmış (İade Edildi) - 10 gün önce
            new()
            {
                MusteriId = musteri1.Id,
                AracId = araclar[1].Id, // Corolla
                IslemYapanPersonelId = personel1.Id,
                BaslangicTarihi = today.AddDays(-14),
                BitisTarihi = today.AddDays(-10),
                GunSayisi = 4,
                GunlukUcretSnapshot = 2100m,
                ToplamUcret = 8400m,
                GecikmeUcreti = 0m,
                Durum = KiralamaDurumu.IadeEdildi,
                OlusturmaTarihi = today.AddDays(-15),
                GuncellemeTarihi = today.AddDays(-10),
                TeslimTarihi = today.AddDays(-14).AddHours(9),
                TeslimKilometresi = 17500,
                TeslimHasarNotu = "Hasarsız teslim edildi.",
                IadeTarihi = today.AddDays(-10).AddHours(10),
                IadeKilometresi = 18200,
                IadeHasarNotu = "Hasarsız ve temiz teslim alındı."
            },
            // Tamamlanmış (Bugün iade edilen)
            new()
            {
                MusteriId = musteri2.Id,
                AracId = araclar[0].Id, // Clio
                IslemYapanPersonelId = personel1.Id,
                BaslangicTarihi = today.AddDays(-3),
                BitisTarihi = today,
                GunSayisi = 3,
                GunlukUcretSnapshot = 1450m,
                ToplamUcret = 4350m,
                GecikmeUcreti = 0m,
                Durum = KiralamaDurumu.IadeEdildi,
                OlusturmaTarihi = today.AddDays(-4),
                GuncellemeTarihi = DateTime.Now.AddHours(-2),
                TeslimTarihi = today.AddDays(-3).AddHours(10),
                TeslimKilometresi = 24100,
                TeslimHasarNotu = "Sorunsuz teslim.",
                IadeTarihi = DateTime.Now.AddHours(-2),
                IadeKilometresi = 24500,
                IadeHasarNotu = "Sorunsuz iade alındı."
            },
            // Tamamlanmış - BMW Lüks (5 gün önce)
            new()
            {
                MusteriId = musteri3.Id,
                AracId = araclar[4].Id, // BMW 320i
                IslemYapanPersonelId = personel2.Id,
                BaslangicTarihi = today.AddDays(-8),
                BitisTarihi = today.AddDays(-5),
                GunSayisi = 3,
                GunlukUcretSnapshot = 4600m,
                ToplamUcret = 13800m,
                GecikmeUcreti = 0m,
                Durum = KiralamaDurumu.IadeEdildi,
                OlusturmaTarihi = today.AddDays(-9),
                GuncellemeTarihi = today.AddDays(-5),
                TeslimTarihi = today.AddDays(-8).AddHours(11),
                TeslimKilometresi = 12100,
                TeslimHasarNotu = "Eksiksiz teslim edildi.",
                IadeTarihi = today.AddDays(-5).AddHours(11),
                IadeKilometresi = 12600,
                IadeHasarNotu = "Hasarsız iade."
            },
            // Aktif Kiralandı (Bugün teslim edildi)
            new()
            {
                MusteriId = musteri1.Id,
                AracId = araclar[3].Id, // TOGG T10X
                IslemYapanPersonelId = personel1.Id,
                BaslangicTarihi = today,
                BitisTarihi = today.AddDays(3),
                GunSayisi = 3,
                GunlukUcretSnapshot = 3400m,
                ToplamUcret = 10200m,
                GecikmeUcreti = 0m,
                Durum = KiralamaDurumu.Kiralandi,
                OlusturmaTarihi = today.AddDays(-2),
                GuncellemeTarihi = DateTime.Now.AddHours(-3),
                TeslimTarihi = DateTime.Now.AddHours(-3),
                TeslimKilometresi = 9800,
                TeslimHasarNotu = "Şarj %95, hasarsız teslim edildi."
            },
            // GECİKMİŞ Aktif Kiralama (Planlanan bitiş tarihi 2 gün önce!)
            new()
            {
                MusteriId = musteri2.Id,
                AracId = araclar[2].Id, // Hyundai Tucson
                IslemYapanPersonelId = personel2.Id,
                BaslangicTarihi = today.AddDays(-6),
                BitisTarihi = today.AddDays(-2),
                GunSayisi = 4,
                GunlukUcretSnapshot = 2950m,
                ToplamUcret = 11800m,
                GecikmeUcreti = 0m,
                Durum = KiralamaDurumu.Kiralandi,
                OlusturmaTarihi = today.AddDays(-7),
                GuncellemeTarihi = today.AddDays(-6),
                TeslimTarihi = today.AddDays(-6).AddHours(9),
                TeslimKilometresi = 31400,
                TeslimHasarNotu = "Sol ön tamponda hafif çizik mevcut."
            },
            // Onaylandı (Bugün teslimi bekleniyor)
            new()
            {
                MusteriId = musteri3.Id,
                AracId = araclar[5].Id, // Fiat Egea
                IslemYapanPersonelId = personel1.Id,
                BaslangicTarihi = today,
                BitisTarihi = today.AddDays(4),
                GunSayisi = 4,
                GunlukUcretSnapshot = 1250m,
                ToplamUcret = 5000m,
                GecikmeUcreti = 0m,
                Durum = KiralamaDurumu.Onaylandi,
                OlusturmaTarihi = today.AddDays(-1),
                GuncellemeTarihi = today.AddDays(-1),
                MusteriNotu = "Saat 14:00 civarı şubeden teslim alacağım."
            },
            // Beklemede (Müşteri 1'in yeni talebi - iptal veya onay testi için)
            new()
            {
                MusteriId = musteri1.Id,
                AracId = araclar[1].Id, // Toyota Corolla
                BaslangicTarihi = today.AddDays(2),
                BitisTarihi = today.AddDays(5),
                GunSayisi = 3,
                GunlukUcretSnapshot = 2100m,
                ToplamUcret = 6300m,
                GecikmeUcreti = 0m,
                Durum = KiralamaDurumu.Beklemede,
                OlusturmaTarihi = DateTime.Now.AddHours(-1),
                GuncellemeTarihi = DateTime.Now.AddHours(-1),
                MusteriNotu = "Bebek koltuğu talep ediyorum."
            },
            // Beklemede (Müşteri 3'ün yeni talebi)
            new()
            {
                MusteriId = musteri3.Id,
                AracId = araclar[6].Id, // Ford Tourneo Courier
                BaslangicTarihi = today.AddDays(1),
                BitisTarihi = today.AddDays(4),
                GunSayisi = 3,
                GunlukUcretSnapshot = 1750m,
                ToplamUcret = 5250m,
                GecikmeUcreti = 0m,
                Durum = KiralamaDurumu.Beklemede,
                OlusturmaTarihi = DateTime.Now.AddMinutes(-40),
                GuncellemeTarihi = DateTime.Now.AddMinutes(-40),
                MusteriNotu = "Fuar taşımacılığı için kiralıyorum."
            }
        };

        db.Kiralamalar.AddRange(kiralamalar);
        db.SaveChanges();

        // Durum geçmişi kayıtları
        foreach (var k in kiralamalar)
        {
            db.KiralamaGecmisleri.Add(new KiralamaGecmisi
            {
                KiralamaId = k.Id,
                OncekiDurum = null,
                YeniDurum = k.Durum,
                DegistirenKullaniciId = k.IslemYapanPersonelId ?? k.MusteriId,
                Tarih = k.GuncellemeTarihi,
                Aciklama = "Başlangıç verisi oluşturuldu."
            });
        }

        db.SaveChanges();
    }
}
