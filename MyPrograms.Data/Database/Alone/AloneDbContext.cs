using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Entities.Alone;

namespace MyPrograms.Data.Database.Alone;

public partial class AloneDbContext : DbContext
{
    public AloneDbContext(DbContextOptions<AloneDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Error> Errors { get; set; }

    public virtual DbSet<One_soc> One_socs { get; set; }

    public virtual DbSet<adre> adres { get; set; }

    public virtual DbSet<alone> alones { get; set; }

    public virtual DbSet<alone_time> alone_times { get; set; }

    public virtual DbSet<category> categories { get; set; }

    public virtual DbSet<category_time> category_times { get; set; }

    public virtual DbSet<config> configs { get; set; }

    public virtual DbSet<country> countries { get; set; }

    public virtual DbSet<dead> deads { get; set; }

    public virtual DbSet<disability> disabilities { get; set; }

    public virtual DbSet<dublicate> dublicates { get; set; }

    public virtual DbSet<dublicate_no> dublicate_nos { get; set; }

    public virtual DbSet<every_set> every_sets { get; set; }

    public virtual DbSet<family> families { get; set; }

    public virtual DbSet<help> helps { get; set; }

    public virtual DbSet<history> histories { get; set; }

    public virtual DbSet<jilUsl> jilUsls { get; set; }

    public virtual DbSet<kinder> kinders { get; set; }

    public virtual DbSet<nad_obsl> nad_obsls { get; set; }

    public virtual DbSet<operation> operations { get; set; }

    public virtual DbSet<piple_GISSZ> piple_GISSZs { get; set; }

    public virtual DbSet<protivopojar> protivopojars { get; set; }

    public virtual DbSet<relative> relatives { get; set; }

    public virtual DbSet<selsovet> selsovets { get; set; }

    public virtual DbSet<single> singles { get; set; }

    public virtual DbSet<sojitel> sojitels { get; set; }

    public virtual DbSet<spec_soc> spec_socs { get; set; }

    public virtual DbSet<speziolist> speziolists { get; set; }

    public virtual DbSet<statusKanal> statusKanals { get; set; }

    public virtual DbSet<statusOtopl> statusOtopls { get; set; }

    public virtual DbSet<statusPlitum> statusPlita { get; set; }

    public virtual DbSet<statusWoter> statusWoters { get; set; }

    public virtual DbSet<survey> surveys { get; set; }

    public virtual DbSet<typeHelp> typeHelps { get; set; }

    public virtual DbSet<zakritie> zakrities { get; set; }

    public virtual DbSet<zemelnii> zemelniis { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Error>(entity =>
        {
            entity.HasKey(e => e.key_errors).HasName("PK__Errors__379F9E076E8B6712");
        });

        modelBuilder.Entity<One_soc>(entity =>
        {
            entity.HasKey(e => e.key_one_soc).HasName("PK__One_soc__C80A566F7CD98669");

            entity.ToTable("One_soc");
        });

        modelBuilder.Entity<adre>(entity =>
        {
            entity.HasKey(e => e.key_adres).HasName("PK__adres__60879AEB2DB1C7EE");

            entity.Property(e => e.housing).HasMaxLength(3);
            entity.Property(e => e.street).HasMaxLength(100);

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.adres)
                .HasForeignKey(d => d.fk_alone)
                .HasConstraintName("FK__adres__fk_alone__2F9A1060");

            entity.HasOne(d => d.fk_everyNavigation).WithMany(p => p.adres)
                .HasForeignKey(d => d.fk_every)
                .HasConstraintName("FK__adres__fk_every__345EC57D");
        });

        modelBuilder.Entity<alone>(entity =>
        {
            entity.HasKey(e => e.key_alone).HasName("PK__alone__A95B696A267ABA7A");

            entity.ToTable("alone");

            entity.Property(e => e.phone).HasMaxLength(15);
            entity.Property(e => e.placeWork).HasMaxLength(100);

            entity.HasOne(d => d.fk_countryNavigation).WithMany(p => p.alones)
                .HasForeignKey(d => d.fk_country)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__alone__fk_countr__286302EC");
        });

        modelBuilder.Entity<alone_time>(entity =>
        {
            entity.HasKey(e => e.key_alone_time).HasName("PK__alone_ti__4753418D3B0BC30C");

            entity.ToTable("alone_time");

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.alone_times)
                .HasForeignKey(d => d.fk_alone)
                .HasConstraintName("FK__alone_tim__fk_al__3CF40B7E");

            entity.HasOne(d => d.fk_every_set_operationNavigation).WithMany(p => p.alone_times)
                .HasForeignKey(d => d.fk_every_set_operation)
                .HasConstraintName("FK__alone_tim__opera__3DE82FB7");
        });

        modelBuilder.Entity<category>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("category", tb =>
                {
                    tb.HasTrigger("categoryTime");
                    tb.HasTrigger("categoryTimeDelete");
                });

            entity.HasIndex(e => e.fk_alone, "category_index");

            entity.Property(e => e.category1).HasColumnName("category");

            entity.HasOne(d => d.fk_aloneNavigation).WithMany()
                .HasForeignKey(d => d.fk_alone)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__category__fk_alo__47DBAE45");

            entity.HasOne(d => d.fk_userNavigation).WithMany()
                .HasForeignKey(d => d.fk_user)
                .HasConstraintName("FK__category__fk_use__3C89F72A");
        });

        modelBuilder.Entity<category_time>(entity =>
        {
            entity.HasKey(e => e.key_category_time).HasName("PK__category__9436134936470DEF");

            entity.ToTable("category_time");

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.category_times)
                .HasForeignKey(d => d.fk_alone)
                .HasConstraintName("FK__category___fk_al__382F5661");

            entity.HasOne(d => d.usersNavigation).WithMany(p => p.category_times)
                .HasForeignKey(d => d.users)
                .HasConstraintName("FK__category___users__2E3BD7D3");
        });

        modelBuilder.Entity<config>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("config");

            entity.Property(e => e.name).HasMaxLength(20);
            entity.Property(e => e.val).HasMaxLength(10);
        });

        modelBuilder.Entity<country>(entity =>
        {
            entity.HasKey(e => e.key_country).HasName("PK__country__331428F003317E3D");

            entity.ToTable("country");

            entity.HasIndex(e => e.country1, "по country");

            entity.Property(e => e.country1)
                .HasMaxLength(50)
                .HasColumnName("country");
            entity.Property(e => e.zam).HasMaxLength(50);

            entity.HasOne(d => d.fk_selsovetNavigation).WithMany(p => p.countries)
                .HasForeignKey(d => d.fk_selsovet)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__country__fk_sels__0519C6AF");
        });

        modelBuilder.Entity<dead>(entity =>
        {
            entity.HasKey(e => e.key_dead).HasName("PK__dead__8F9B05271C873BEC");

            entity.ToTable("dead", tb => tb.HasTrigger("cheack_add"));

            entity.Property(e => e.adres).HasMaxLength(100);
            entity.Property(e => e.dop).HasMaxLength(100);
            entity.Property(e => e.fio).HasMaxLength(100);
            entity.Property(e => e.operation).HasMaxLength(10);
        });

        modelBuilder.Entity<disability>(entity =>
        {
            entity.HasKey(e => e.key_disability).HasName("PK__disabili__EBD961D35D60DB10");

            entity.ToTable("disability");

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.disabilities)
                .HasForeignKey(d => d.fk_alone)
                .HasConstraintName("FK__disabilit__fk_al__6225902D");

            entity.HasOne(d => d.fk_everNavigation).WithMany(p => p.disabilities)
                .HasForeignKey(d => d.fk_ever)
                .HasConstraintName("FK__disabilit__fk_ev__5F492382");
        });

        modelBuilder.Entity<dublicate>(entity =>
        {
            entity.HasKey(e => e.key_dublicate).HasName("PK__dublicat__B22291F1467D75B8");

            entity.ToTable("dublicate");

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.dublicates)
                .HasForeignKey(d => d.fk_alone)
                .HasConstraintName("FK__dublicate__fk_al__4865BE2A");
        });

        modelBuilder.Entity<dublicate_no>(entity =>
        {
            entity.HasKey(e => e.key_dublicate_no).HasName("PK__dublicat__4B1E18894B422AD5");

            entity.ToTable("dublicate_no");

            entity.HasOne(d => d.fk_alone_oneNavigation).WithMany(p => p.dublicate_nofk_alone_oneNavigations)
                .HasForeignKey(d => d.fk_alone_one)
                .HasConstraintName("FK__dublicate__fk_al__4D2A7347");

            entity.HasOne(d => d.fk_alone_twoNavigation).WithMany(p => p.dublicate_nofk_alone_twoNavigations)
                .HasForeignKey(d => d.fk_alone_two)
                .HasConstraintName("FK__dublicate__fk_al__4E1E9780");
        });

        modelBuilder.Entity<every_set>(entity =>
        {
            entity.HasKey(e => e.key_every).HasName("PK__every_se__C8D5885A32767D0B");

            entity.ToTable("every_set");

            entity.Property(e => e.name).HasMaxLength(50);
        });

        modelBuilder.Entity<family>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("family");

            entity.Property(e => e.family1)
                .HasMaxLength(100)
                .HasColumnName("family");
            entity.Property(e => e.name).HasMaxLength(100);
            entity.Property(e => e.surname).HasMaxLength(100);

            entity.HasOne(d => d.fk_aloneNavigation).WithMany()
                .HasForeignKey(d => d.fk_alone)
                .HasConstraintName("FK__family__fk_famil__318258D2");
        });

        modelBuilder.Entity<help>(entity =>
        {
            entity.HasKey(e => e.key_help).HasName("PK__help__1D8B08E0403A8C7D");

            entity.ToTable("help");

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.helps)
                .HasForeignKey(d => d.fk_alone)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__help__fk_alone__4316F928");

            entity.HasOne(d => d.fk_typeHelpNavigation).WithMany(p => p.helps)
                .HasForeignKey(d => d.fk_typeHelp)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__help__fk_typeHel__4222D4EF");
        });

        modelBuilder.Entity<history>(entity =>
        {
            entity.HasKey(e => e.key_history).HasName("PK__history__945FA89ED82A2F66");

            entity.ToTable("history");

            entity.Property(e => e.dates).HasColumnType("datetime");
            entity.Property(e => e.operation).HasMaxLength(50);

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.histories)
                .HasForeignKey(d => d.fk_alone)
                .HasConstraintName("FK__history__fk_alon__2C538F61");

            entity.HasOne(d => d.fk_speziolistNavigation).WithMany(p => p.histories)
                .HasForeignKey(d => d.fk_speziolist)
                .HasConstraintName("FK__history__fk_spez__2B5F6B28");
        });

        modelBuilder.Entity<jilUsl>(entity =>
        {
            entity.HasKey(e => e.key_jilUsl).HasName("PK__jilUsl__0792EDE21ED998B2");

            entity.ToTable("jilUsl");

            entity.Property(e => e.place).HasMaxLength(15);

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.jilUsls)
                .HasForeignKey(d => d.fk_alone)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("alone_fk");

            entity.HasOne(d => d.fk_kanalNavigation).WithMany(p => p.jilUsls)
                .HasForeignKey(d => d.fk_kanal)
                .HasConstraintName("FK__jilUsl__fk_kanal__22AA2996");

            entity.HasOne(d => d.fk_otoplNavigation).WithMany(p => p.jilUsls)
                .HasForeignKey(d => d.fk_otopl)
                .HasConstraintName("FK__jilUsl__fk_otopl__239E4DCF");

            entity.HasOne(d => d.fk_plitaNavigation).WithMany(p => p.jilUsls)
                .HasForeignKey(d => d.fk_plita)
                .HasConstraintName("FK__jilUsl__fk_plita__21B6055D");

            entity.HasOne(d => d.fk_woterNavigation).WithMany(p => p.jilUsls)
                .HasForeignKey(d => d.fk_woter)
                .HasConstraintName("FK__jilUsl__fk_woter__20C1E124");
        });

        modelBuilder.Entity<kinder>(entity =>
        {
            entity.HasKey(e => e.key_kinder).HasName("PK__kinder__1E69F8A34AB81AF0");

            entity.ToTable("kinder");

            entity.Property(e => e.adres).HasMaxLength(100);
            entity.Property(e => e.fio).HasMaxLength(100);
            entity.Property(e => e.placeWork).HasMaxLength(100);

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.kinders)
                .HasForeignKey(d => d.fk_alone)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__kinder__fk_alone__4CA06362");
        });

        modelBuilder.Entity<nad_obsl>(entity =>
        {
            entity.HasKey(e => e.key_nadObsl).HasName("PK__nad_obsl__AD12F3835E8A0973");

            entity.ToTable("nad_obsl");

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.nad_obsls)
                .HasForeignKey(d => d.fk_alone)
                .HasConstraintName("FK__nad_obsl__fk_alo__625A9A57");

            entity.HasOne(d => d.fk_operationNavigation).WithMany(p => p.nad_obsls)
                .HasForeignKey(d => d.fk_operation)
                .HasConstraintName("FK__nad_obsl__fk_ope__6166761E");

            entity.HasOne(d => d.fk_soc_rabNavigation).WithMany(p => p.nad_obsls)
                .HasForeignKey(d => d.fk_soc_rab)
                .HasConstraintName("FK_nad_obsl_speziolist");
        });

        modelBuilder.Entity<operation>(entity =>
        {
            entity.HasKey(e => e.key_operation);

            entity.ToTable("operation");

            entity.Property(e => e.key_operation).ValueGeneratedNever();
            entity.Property(e => e.operation1)
                .HasMaxLength(30)
                .HasColumnName("operation");
        });

        modelBuilder.Entity<piple_GISSZ>(entity =>
        {
            entity.HasKey(e => e.key_piple).HasName("PK__piple_GI__E73E80924E61FF97");

            entity.ToTable("piple_GISSZ");

            entity.Property(e => e.apartament).HasMaxLength(5);
            entity.Property(e => e.family).HasMaxLength(50);
            entity.Property(e => e.name).HasMaxLength(50);
            entity.Property(e => e.surname).HasMaxLength(50);
            entity.Property(e => e.typeAdr).HasMaxLength(10);

            entity.HasOne(d => d.fk_countryNavigation).WithMany(p => p.piple_GISSZs)
                .HasForeignKey(d => d.fk_country)
                .HasConstraintName("FK__piple_GIS__fk_co__25DB9BFC");
        });

        modelBuilder.Entity<protivopojar>(entity =>
        {
            entity.HasKey(e => e.key_protivopojar).HasName("PK__protivop__D4E7EFAE4F7CD00D");

            entity.ToTable("protivopojar");

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.protivopojars)
                .HasForeignKey(d => d.fk_alone)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__protivopo__fk_al__5165187F");
        });

        modelBuilder.Entity<relative>(entity =>
        {
            entity.HasKey(e => e.key_relative).HasName("PK__relative__497C67E43587F3E0");

            entity.Property(e => e.dop).HasMaxLength(100);
            entity.Property(e => e.fio).HasMaxLength(50);

            entity.HasOne(d => d.fk_familyNavigation).WithMany(p => p.relatives)
                .HasForeignKey(d => d.fk_family)
                .HasConstraintName("FK__relatives__fk_fa__37703C52");

            entity.HasOne(d => d.relationshipsNavigation).WithMany(p => p.relatives)
                .HasForeignKey(d => d.relationships)
                .HasConstraintName("FK_relatives_every_set");
        });

        modelBuilder.Entity<selsovet>(entity =>
        {
            entity.HasKey(e => e.key_selsovet).HasName("PK__selsovet__916450667F60ED59");

            entity.ToTable("selsovet");

            entity.HasIndex(e => e.selsovet1, "со сельсовету");

            entity.Property(e => e.selsovet1)
                .HasMaxLength(50)
                .HasColumnName("selsovet");
        });

        modelBuilder.Entity<single>(entity =>
        {
            entity.HasKey(e => e.key_single).HasName("PK__single__7BF84D6A24285DB4");

            entity.ToTable("single");

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.singles)
                .HasForeignKey(d => d.fk_alone)
                .HasConstraintName("FK__single__fk_alone__2610A626");

            entity.HasOne(d => d.nad_obslNavigation).WithMany(p => p.singles)
                .HasForeignKey(d => d.nad_obsl)
                .HasConstraintName("FK__single__nad_obsl__2704CA5F");
        });

        modelBuilder.Entity<sojitel>(entity =>
        {
            entity.HasKey(e => e.key_sojitel).HasName("PK__sojitel__79D1DB030BC6C43E");

            entity.ToTable("sojitel");

            entity.Property(e => e.dop).HasMaxLength(100);
            entity.Property(e => e.family).HasMaxLength(100);
            entity.Property(e => e.name).HasMaxLength(100);
            entity.Property(e => e.surname).HasMaxLength(100);

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.sojitels)
                .HasForeignKey(d => d.fk_alone)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("sojitel_fk");
        });

        modelBuilder.Entity<spec_soc>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("spec_soc");

            entity.Property(e => e.key_spec_soc).ValueGeneratedOnAdd();

            entity.HasOne(d => d.fk_socRabotnikNavigation).WithMany()
                .HasForeignKey(d => d.fk_socRabotnik)
                .HasConstraintName("FK_spec_soc_speziolist");

            entity.HasOne(d => d.fk_speciolistNavigation).WithMany()
                .HasForeignKey(d => d.fk_speciolist)
                .HasConstraintName("FK__spec_soc__fk_spe__6442E2C9");
        });

        modelBuilder.Entity<speziolist>(entity =>
        {
            entity.HasKey(e => e.key_speziolist).HasName("PK__spezioli__EC468DB332E0915F");

            entity.ToTable("speziolist");

            entity.Property(e => e.date_last).HasColumnType("datetime");
            entity.Property(e => e.date_register).HasColumnType("datetime");
            entity.Property(e => e.fio).HasMaxLength(100);

            entity.HasOne(d => d.fk_roleNavigation).WithMany(p => p.speziolists)
                .HasForeignKey(d => d.fk_role)
                .HasConstraintName("FK_speziolist_role");
        });

        modelBuilder.Entity<statusKanal>(entity =>
        {
            entity.HasKey(e => e.key_statusKanal).HasName("PK__statusKa__106B191B173876EA");

            entity.ToTable("statusKanal");

            entity.Property(e => e.statusKanal1)
                .HasMaxLength(15)
                .HasColumnName("statusKanal");
        });

        modelBuilder.Entity<statusOtopl>(entity =>
        {
            entity.HasKey(e => e.key_statusOtopl).HasName("PK__statusOt__B89330BA1B0907CE");

            entity.ToTable("statusOtopl");

            entity.Property(e => e.statusOtopl1)
                .HasMaxLength(20)
                .HasColumnName("statusOtopl");
        });

        modelBuilder.Entity<statusPlitum>(entity =>
        {
            entity.HasKey(e => e.key_statusPlita).HasName("PK__statusPl__47C39C5D1367E606");

            entity.Property(e => e.statusPlita).HasMaxLength(15);
        });

        modelBuilder.Entity<statusWoter>(entity =>
        {
            entity.HasKey(e => e.key_statusWoter).HasName("PK__statusWo__0E5C5D720F975522");

            entity.ToTable("statusWoter");

            entity.Property(e => e.statusWoter1)
                .HasMaxLength(15)
                .HasColumnName("statusWoter");
        });

        modelBuilder.Entity<survey>(entity =>
        {
            entity.HasKey(e => e.key_survey).HasName("PK__survey__EEBF786E36B12243");

            entity.ToTable("survey");

            entity.HasIndex(e => e.fk_alone, "fk_alon");

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.surveys)
                .HasForeignKey(d => d.fk_alone)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__survey__fk_alone__398D8EEE");

            entity.HasOne(d => d.fk_speziolistNavigation).WithMany(p => p.surveys)
                .HasForeignKey(d => d.fk_speziolist)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__survey__fk_spezi__38996AB5");
        });

        modelBuilder.Entity<typeHelp>(entity =>
        {
            entity.HasKey(e => e.key_typeHelp).HasName("PK__typeHelp__B6F6DE023C69FB99");

            entity.ToTable("typeHelp");

            entity.Property(e => e.typeHelp1)
                .HasMaxLength(50)
                .HasColumnName("typeHelp");
        });

        modelBuilder.Entity<zakritie>(entity =>
        {
            entity.HasKey(e => e.key_zakritie).HasName("PK__zakritie__4E9B1F8355C9AE70");

            entity.ToTable("zakritie");

            entity.Property(e => e.dates).HasColumnType("datetime");

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.zakrities)
                .HasForeignKey(d => d.fk_alone)
                .HasConstraintName("FK__zakritie__fk_alo__6497E884");

            entity.HasOne(d => d.fk_every_setNavigation).WithMany(p => p.zakrities)
                .HasForeignKey(d => d.fk_every_set)
                .HasConstraintName("FK__zakritie__fk_eve__658C0CBD");
        });

        modelBuilder.Entity<zemelnii>(entity =>
        {
            entity.HasKey(e => e.key_zemelnii).HasName("PK__zemelnii__31AD59C02E1BDC42");

            entity.ToTable("zemelnii");

            entity.Property(e => e.place_zem).HasMaxLength(10);
            entity.Property(e => e.prius_uch).HasMaxLength(20);

            entity.HasOne(d => d.fk_aloneNavigation).WithMany(p => p.zemelniis)
                .HasForeignKey(d => d.fk_alone)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__zemelnii__fk_alo__300424B4");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
