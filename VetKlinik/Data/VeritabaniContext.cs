using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data
{
    public class VeritabaniContext : DbContext
    {
        public VeritabaniContext(DbContextOptions<VeritabaniContext> options) : base(options)
        {
        }

        public DbSet<Klinik> Klinikler { get; set; }
        public DbSet<Hizmet> Hizmetler { get; set; }
        public DbSet<Veteriner> Veterinerler { get; set; }
        public DbSet<CalismaSaati> CalismaSaatleri { get; set; }
        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
        public DbSet<AsiKaydi> AsiKayitlari { get; set; }
        public DbSet<Randevu> Randevular { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // veteriner - hizmet coka cok iliski, ara tablonun adini biz verdik
            modelBuilder.Entity<Veteriner>()
                .HasMany(v => v.Hizmetler)
                .WithMany(h => h.Veterinerler)
                .UsingEntity(t => t.ToTable("VeterinerHizmetleri"));

            // randevusu olan hizmet / veteriner silinmesin, once randevular halledilmeli
            modelBuilder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany()
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            // hayvan silinirse randevulari ve asilari da silinsin
            modelBuilder.Entity<Randevu>()
                .HasOne(r => r.EvcilHayvan)
                .WithMany(e => e.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AsiKaydi>()
                .HasOne(a => a.EvcilHayvan)
                .WithMany(e => e.AsiKayitlari)
                .HasForeignKey(a => a.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            // sqlite decimal tipini desteklemedigi icin double olarak sakliyoruz
            modelBuilder.Entity<Hizmet>().Property(h => h.Ucret).HasConversion<double>();
            modelBuilder.Entity<Randevu>().Property(r => r.Ucret).HasConversion<double>();
        }
    }
}
