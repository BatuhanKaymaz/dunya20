using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Dunya20.Veri;

public class DunyaDb(DbContextOptions<DunyaDb> secenek) : IdentityDbContext<Kullanici, IdentityRole<Guid>, Guid>(secenek), IDataProtectionKeyContext
{
    /// <summary>Çerez şifreleme anahtarları: sunucu yeniden başlasa da oturumlar düşmesin (ücretsiz sunucunun diski kalıcı değil).</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
    public DbSet<Oyuncu> Oyuncular => Set<Oyuncu>();
    public DbSet<Oda> Odalar => Set<Oda>();
    public DbSet<Kronik> Kronikler => Set<Kronik>();
    public DbSet<Mesaj> Mesajlar => Set<Mesaj>();
    public DbSet<Bina> Binalar => Set<Bina>();
    public DbSet<Gorev> Gorevler => Set<Gorev>();
    public DbSet<BinaOylamasi> BinaOylamalari => Set<BinaOylamasi>();
    public DbSet<BinaOyu> BinaOylari => Set<BinaOyu>();
    public DbSet<Ittifak> Ittifaklar => Set<Ittifak>();
    public DbSet<Sikayet> Sikayetler => Set<Sikayet>();
    public DbSet<Bildirim> Bildirimler => Set<Bildirim>();
    public DbSet<YilRaporu> YilRaporlari => Set<YilRaporu>();
    public DbSet<Secim> Secimler => Set<Secim>();
    public DbSet<Rozet> Rozetler => Set<Rozet>();
    public DbSet<OyuncuEngeli> OyuncuEngelleri => Set<OyuncuEngeli>();
    public DbSet<SezonSonucu> SezonSonuclari => Set<SezonSonucu>();
    public DbSet<SecimAday> SecimAdaylari => Set<SecimAday>();
    public DbSet<SecimOyu> SecimOylari => Set<SecimOyu>();
    public DbSet<Duyuru> Duyurular => Set<Duyuru>();
    public DbSet<Takas> Takaslar => Set<Takas>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        base.OnModelCreating(m);
        m.Entity<Oda>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(40);
            e.Property(x => x.DavetKodu).HasMaxLength(16);
            e.HasIndex(x => x.DavetKodu).IsUnique();
            e.HasIndex(x => x.SefId);
        });
        m.Entity<Oyuncu>(e =>
        {
            e.HasOne(x => x.Kullanici).WithOne().HasForeignKey<Oyuncu>(x => x.Id).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Oda).WithMany(o => o.Oyuncular).HasForeignKey(x => x.OdaId).OnDelete(DeleteBehavior.SetNull);
            e.Property(x => x.Meslek).HasMaxLength(20);
            e.Property(x => x.Durum).HasMaxLength(20);
            e.HasIndex(x => x.OdaId);
        });
        m.Entity<Kronik>(e => e.HasIndex(x => new { x.OdaId, x.Zaman }));
        m.Entity<Bina>(e =>
        {
            e.Property(x => x.Tur).HasMaxLength(30);
            e.HasOne<Oda>().WithMany().HasForeignKey(x => x.OdaId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.OdaId, x.Tur }).IsUnique();
        });
        m.Entity<BinaOylamasi>(e =>
        {
            e.HasOne<Oda>().WithMany().HasForeignKey(x => x.OdaId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.OdaId, x.Tip }).IsUnique().HasFilter("\"Acik\" = true");          // odada türü başına tek açık oylama
        });
        m.Entity<OyuncuEngeli>(e => e.HasKey(x => new { x.Engelleyen, x.Engellenen }));
        m.Entity<Mesaj>(e => e.Property(x => x.Kanal).HasMaxLength(10));
        m.Entity<Rozet>(e => { e.HasIndex(x => x.OyuncuId); e.Property(x => x.Tur).HasMaxLength(10); e.Property(x => x.KabileAdi).HasMaxLength(60); });
        m.Entity<SezonSonucu>(e => { e.HasOne<Oda>().WithMany().HasForeignKey(x => x.OdaId).OnDelete(DeleteBehavior.Cascade); e.HasIndex(x => new { x.OdaId, x.Sezon }); });
        m.Entity<Secim>(e => { e.HasOne<Oda>().WithMany().HasForeignKey(x => x.OdaId).OnDelete(DeleteBehavior.Cascade); e.HasIndex(x => x.OdaId).IsUnique().HasFilter("\"Acik\" = true"); e.Property(x => x.Tip).HasMaxLength(10); e.Property(x => x.Sonuc).HasMaxLength(100); });
        m.Entity<SecimAday>(e => { e.HasKey(x => new { x.SecimId, x.OyuncuId }); e.HasOne<Secim>().WithMany().HasForeignKey(x => x.SecimId).OnDelete(DeleteBehavior.Cascade); });
        m.Entity<SecimOyu>(e => { e.HasKey(x => new { x.SecimId, x.OyuncuId }); e.HasOne<Secim>().WithMany().HasForeignKey(x => x.SecimId).OnDelete(DeleteBehavior.Cascade); e.Property(x => x.Secilen).HasMaxLength(40); });
        m.Entity<YilRaporu>(e => { e.HasOne<Oda>().WithMany().HasForeignKey(x => x.OdaId).OnDelete(DeleteBehavior.Cascade); e.HasIndex(x => new { x.OdaId, x.Yil }); e.Property(x => x.Olaylar).HasMaxLength(200); e.Property(x => x.CagNotu).HasMaxLength(300); });
        m.Entity<Bildirim>(e => { e.Property(x => x.Tur).HasMaxLength(20); e.Property(x => x.Metin).HasMaxLength(200); e.HasIndex(x => new { x.OyuncuId, x.Okundu, x.Id }); });
        m.Entity<Sikayet>(e =>
        {
            e.Property(x => x.Neden).HasMaxLength(300); e.Property(x => x.Karar).HasMaxLength(200);
            e.HasIndex(x => new { x.Kimden, x.Hedef }).IsUnique().HasFilter("\"Acik\" = true");     // aynı kişiye tek açık şikâyet
            e.HasIndex(x => x.Acik);
        });
        m.Entity<Duyuru>(e => { e.Property(x => x.Metin).HasMaxLength(300); e.Property(x => x.Id).ValueGeneratedNever(); });
        m.Entity<Oda>(e => e.Property(x => x.Aciklama).HasMaxLength(140));
        m.Entity<Ittifak>(e =>
        {
            e.HasOne<Oda>().WithMany().HasForeignKey(x => x.OdaA).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Oda>().WithMany().HasForeignKey(x => x.OdaB).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.OdaA, x.OdaB });
            e.Property(x => x.Durum).HasMaxLength(10);
        });
        m.Entity<Takas>(e =>
        {
            e.HasOne<Oda>().WithMany().HasForeignKey(x => x.VerenOda).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Oda>().WithMany().HasForeignKey(x => x.AlanOda).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.VerTur).HasMaxLength(10); e.Property(x => x.IsteTur).HasMaxLength(10); e.Property(x => x.Durum).HasMaxLength(10);
        });
        m.Entity<BinaOyu>(e =>
        {
            e.HasKey(x => new { x.OylamaId, x.OyuncuId });                                // kişi başı tek oy
            e.HasOne<BinaOylamasi>().WithMany().HasForeignKey(x => x.OylamaId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.Tur).HasMaxLength(30);
        });
        m.Entity<Gorev>(e =>
        {
            e.Property(x => x.Kod).HasMaxLength(30);
            e.HasOne<Oda>().WithMany().HasForeignKey(x => x.OdaId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.OyuncuId, x.Baslangic });
            e.HasIndex(x => x.OyuncuId).IsUnique().HasFilter("\"Toplandi\" = false");   // oyuncu başına tek açık görev
        });
        m.Entity<Mesaj>(e =>
        {
            e.Property(x => x.Metin).HasMaxLength(500);
            e.HasOne(x => x.Oda).WithMany().HasForeignKey(x => x.OdaId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.OdaId, x.Id });
            e.HasIndex(x => new { x.OyuncuId, x.Zaman });
        });
    }
}

/// <summary>Yalnızca dotnet-ef göçleri için; uygulama bağlantıyı ayarlardan alır.</summary>
public class DunyaDbFabrikasi : IDesignTimeDbContextFactory<DunyaDb>
{
    public DunyaDb CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<DunyaDb>().UseNpgsql("Host=localhost;Database=gecici").Options);
}
