using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Entities.Large;
using MyPrograms.Data.Entities;

namespace MyPrograms.Data.Database;

public partial class LargeAppDbContext(DbContextOptions<LargeAppDbContext> options) : DbContext(options)
{
    public virtual DbSet<Adre> Adres { get; set; }

    public virtual DbSet<Country> Countries { get; set; }

    public virtual DbSet<Family> Families { get; set; }

    public virtual DbSet<Home> Homes { get; set; }

    public virtual DbSet<PaymentSetting> PaymentSettings { get; set; }

    public virtual DbSet<QDuplicateAccount> QDuplicateAccounts { get; set; }

    public virtual DbSet<QDuplicatePerson> QDuplicatePersons { get; set; }

    public virtual DbSet<QFinal> QFinals { get; set; }

    public virtual DbSet<QMainDatum> QMainData { get; set; }

    public virtual DbSet<QReviseMax> QReviseMaxes { get; set; }

    public virtual DbSet<Revise> Revises { get; set; }

    public virtual DbSet<Spravochnik> Spravochniks { get; set; }

    public virtual DbSet<Viplatum> Viplata { get; set; }

    public virtual DbSet<Поиск> Поискs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Adre>(entity =>
        {
            entity.HasKey(e => e.KeyAdres).HasName("Adres$PrimaryKey");

            entity.HasOne(d => d.FkCountryNavigation).WithMany(p => p.Adres).HasConstraintName("Adres$CountryAdres");
        });

        modelBuilder.Entity<Country>(entity =>
        {
            entity.HasKey(e => e.KeyCountry).HasName("Country$PrimaryKey");
        });

        modelBuilder.Entity<Family>(entity =>
        {
            entity.HasKey(e => e.KeyFamily).HasName("Family$PrimaryKey");
        });

        modelBuilder.Entity<Home>(entity =>
        {
            entity.HasKey(e => e.KeyHome).HasName("Home$PrimaryKey");

            entity.HasOne(d => d.FkAdresNavigation).WithMany(p => p.Homes).HasConstraintName("Home$AdresHome");

            entity.HasOne(d => d.FkFamilyNavigation).WithMany(p => p.Homes).HasConstraintName("Home$FamilyHome");
        });

        modelBuilder.Entity<PaymentSetting>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<QDuplicateAccount>(entity =>
        {
            entity.ToView("qDuplicateAccounts");
        });

        modelBuilder.Entity<QDuplicatePerson>(entity =>
        {
            entity.ToView("qDuplicatePersons");
        });

        modelBuilder.Entity<QFinal>(entity =>
        {
            entity.ToView("qFinal");
        });

        modelBuilder.Entity<QMainDatum>(entity =>
        {
            entity.ToView("qMainData");
        });

        modelBuilder.Entity<QReviseMax>(entity =>
        {
            entity.ToView("qReviseMax");
        });

        modelBuilder.Entity<Revise>(entity =>
        {
            entity.HasKey(e => e.KeyRevise).HasName("Revise$PrimaryKey");
        });

        modelBuilder.Entity<Spravochnik>(entity =>
        {
            entity.HasKey(e => e.Код).HasName("Spravochnik$PrimaryKey");
        });

        modelBuilder.Entity<Viplatum>(entity =>
        {
            entity.HasKey(e => e.KeyViplata).HasName("Viplata$PrimaryKey");

            entity.Property(e => e.ProcessViplata).HasDefaultValue(false);
            entity.Property(e => e.SsmaTimeStamp)
                .IsRowVersion()
                .IsConcurrencyToken();

            entity.HasOne(d => d.FkHomeNavigation).WithMany(p => p.Viplata).HasConstraintName("Viplata$HomeViplata");
        });

        modelBuilder.Entity<Поиск>(entity =>
        {
            entity.ToView("Поиск");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
