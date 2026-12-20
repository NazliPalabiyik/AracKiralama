using AracKiralama.App.Models;
using Microsoft.EntityFrameworkCore;

namespace AracKiralama.App.Data;

public class AppDbContext : DbContext
{
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Arac> Araclar => Set<Arac>();
    public DbSet<Kiralama> Kiralamalar => Set<Kiralama>();
    public DbSet<KiralamaGecmisi> KiralamaGecmisleri => Set<KiralamaGecmisi>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Kullanici>(entity =>
        {
            entity.ToTable("Kullanicilar");
            entity.HasIndex(u => u.Eposta).IsUnique();
            entity.Property(u => u.Rol).HasConversion<int>();
        });

        modelBuilder.Entity<Arac>(entity =>
        {
            entity.ToTable("Araclar");
            entity.HasIndex(a => a.Plaka).IsUnique();
            entity.Property(a => a.Durum).HasConversion<int>();
            entity.Property(a => a.GunlukUcret).HasConversion<double>();
        });

        modelBuilder.Entity<Kiralama>(entity =>
        {
            entity.ToTable("Kiralamalar");
            entity.Property(k => k.Durum).HasConversion<int>();
            entity.Property(k => k.GunlukUcretSnapshot).HasConversion<double>();
            entity.Property(k => k.ToplamUcret).HasConversion<double>();
            entity.Property(k => k.GecikmeUcreti).HasConversion<double>();

            entity.HasOne(k => k.Musteri)
                .WithMany(u => u.MusteriKiralamalari)
                .HasForeignKey(k => k.MusteriId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(k => k.IslemYapanPersonel)
                .WithMany(u => u.PersonelIslemleri)
                .HasForeignKey(k => k.IslemYapanPersonelId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(k => k.Arac)
                .WithMany(a => a.Kiralamalar)
                .HasForeignKey(k => k.AracId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<KiralamaGecmisi>(entity =>
        {
            entity.ToTable("KiralamaGecmisleri");
            entity.Property(g => g.OncekiDurum).HasConversion<int?>();
            entity.Property(g => g.YeniDurum).HasConversion<int>();

            entity.HasOne(g => g.Kiralama)
                .WithMany(k => k.DurumGecmisi)
                .HasForeignKey(g => g.KiralamaId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(g => g.DegistirenKullanici)
                .WithMany()
                .HasForeignKey(g => g.DegistirenKullaniciId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
