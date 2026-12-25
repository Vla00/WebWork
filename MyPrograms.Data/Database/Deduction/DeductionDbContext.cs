using Microsoft.EntityFrameworkCore;
using MyPrograms.Data.Entities.Deduction;

namespace MyPrograms.Data.Database.Deduction;

public partial class DeductionDbContext(DbContextOptions<DeductionDbContext> options) : DbContext(options)
{
    public virtual DbSet<Address> Addresses { get; set; }

    public virtual DbSet<ChildDocument> ChildDocuments { get; set; }

    public virtual DbSet<ChildPayment> ChildPayments { get; set; }

    public virtual DbSet<ChildPercentHistory> ChildPercentHistories { get; set; }

    public virtual DbSet<Claimant> Claimants { get; set; }

    public virtual DbSet<Country> Countries { get; set; }

    public virtual DbSet<Document> Documents { get; set; }

    public virtual DbSet<DocumentComment> DocumentComments { get; set; }

    public virtual DbSet<DocumentStatusHistory> DocumentStatusHistories { get; set; }

    public virtual DbSet<DocumentType> DocumentTypes { get; set; }

    public virtual DbSet<ImportedPayment> ImportedPayments { get; set; }

    public virtual DbSet<Person> People { get; set; }

    public virtual DbSet<ProceedingDocument> ProceedingDocuments { get; set; }

    public virtual DbSet<ProceedingFee> ProceedingFees { get; set; }

    public virtual DbSet<Selsovet> Selsovets { get; set; }

    public virtual DbSet<Specialist> Specialists { get; set; }

    public virtual DbSet<Status> Statuses { get; set; }

    public virtual DbSet<DocumentDirection> DocumentDirections { get; set; }

    public virtual DbSet<DocumentConditionHistory> DocumentConditionHistories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Address>(entity =>
        {
            entity.ToTable("Address");

            entity.HasIndex(e => e.CountryId, "IX_Address_CountryId");

            entity.Property(e => e.Apartment).HasMaxLength(20);
            entity.Property(e => e.Building).HasMaxLength(20);
            entity.Property(e => e.House).HasMaxLength(20);
            entity.Property(e => e.Street).HasMaxLength(150);

            entity.HasOne(d => d.Country).WithMany(p => p.Addresses)
                .HasForeignKey(d => d.CountryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Address_Country");
        });

        modelBuilder.Entity<DocumentDirection>(entity =>
        {
            entity.HasKey(e => e.DirectionId);

            entity.ToTable("DocumentDirection");

            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasData(
                new DocumentDirection { DirectionId = 1, Name = "Обязанные" },
                new DocumentDirection { DirectionId = 2, Name = "Алименты" },
                new DocumentDirection { DirectionId = 3, Name = "Удержания" }
            );
        });

        modelBuilder.Entity<DocumentConditionHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId);

            entity.ToTable("DocumentConditionHistory");

            entity.HasIndex(e => e.DocumentId);

            entity.HasIndex(e => e.ClaimantId);

            entity.HasIndex(e => e.RecipientPersonId);

            entity.ToTable("DocumentConditionHistory", table =>
            {
                table.HasCheckConstraint(
                    "CK_DocumentConditionHistory_Recipient",
                    "([ClaimantId] IS NOT NULL AND [RecipientPersonId] IS NULL) OR " +
                    "([ClaimantId] IS NULL AND [RecipientPersonId] IS NOT NULL)");
            });

            entity.Property(e => e.PercentValue)
                .HasColumnType("decimal(5, 2)");

            entity.Property(e => e.TotalDebtAmount)
                .HasColumnType("decimal(18, 2)");

            entity.HasOne(e => e.Document)
                .WithMany(e => e.ConditionHistories)
                .HasForeignKey(e => e.DocumentId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(e => e.Claimant)
                .WithMany(e => e.ConditionHistories)
                .HasForeignKey(e => e.ClaimantId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(e => e.RecipientPerson)
                .WithMany(e => e.RecipientConditionHistories)
                .HasForeignKey(e => e.RecipientPersonId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<ChildDocument>(entity =>
        {
            entity.HasKey(e => e.DocumentId).HasName("PK__ChildDoc__1ABEEF0F5B261B09");

            entity.Property(e => e.DocumentId).ValueGeneratedNever();
            entity.Property(e => e.CurrentPercent).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.RetentionNumber).HasMaxLength(100);
            entity.Property(e => e.TotalDebtAmount).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Document).WithOne(p => p.ChildDocument)
                .HasForeignKey<ChildDocument>(d => d.DocumentId)
                .HasConstraintName("FK_ChildDocuments_Documents");
        });

        modelBuilder.Entity<ChildPayment>(entity =>
        {
            entity.HasKey(e => e.PaymentId)
                .HasName("PK__ChildPay__9B556A38F3C7DE51");

            entity.HasIndex(e => e.DocumentId, "IX_ChildPayments_DocumentId");

            entity.HasIndex(e => new
            {
                e.DocumentId,
                e.PaymentOrderNumber,
                e.TransferDate
            })
                .IsUnique()
                .HasDatabaseName("UX_ChildPayments_Document_Order_Transfer");

            entity.Property(e => e.PaymentOrderNumber)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.Amount)
                .HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Document)
                .WithMany(p => p.ChildPayments)
                .HasForeignKey(d => d.DocumentId)
                .HasConstraintName("FK_ChildPayments_ChildDocuments");
        });

        modelBuilder.Entity<ChildPercentHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId).HasName("PK__ChildPer__4D7B4ABD1E7A9BF5");

            entity.ToTable("ChildPercentHistory");

            entity.Property(e => e.ChangeDocumentNumber).HasMaxLength(100);
            entity.Property(e => e.CreateDate).HasDefaultValueSql("(getdate())", "DF_ChildPercentHistory_CreateDate");
            entity.Property(e => e.PercentValue).HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.Document).WithMany(p => p.ChildPercentHistories)
                .HasForeignKey(d => d.DocumentId)
                .HasConstraintName("FK_ChildPercentHistory_ChildDocuments");
        });

        modelBuilder.Entity<Claimant>(entity =>
        {
            entity.HasKey(e => e.ClaimantId).HasName("PK__Claimant__54D6A5A2597774EE");

            entity.Property(e => e.Address).HasMaxLength(300);
            entity.Property(e => e.Name).HasMaxLength(300);
            entity.Property(e => e.UNP).HasMaxLength(20);
        });

        modelBuilder.Entity<Country>(entity =>
        {
            entity.HasKey(e => e.key_country).HasName("PK_country");

            entity.ToTable("Country");

            entity.Property(e => e.country).HasMaxLength(50);
            entity.Property(e => e.zam).HasMaxLength(50);

            entity.HasOne(d => d.fk_selsovetNavigation).WithMany(p => p.Countries)
                .HasForeignKey(d => d.fk_selsovet)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_country_selsovet");
        });

        modelBuilder.Entity<Document>(entity =>
        {
            entity.HasKey(e => e.DocumentId).HasName("PK__Document__1ABEEF0FB4A9B51B");

            entity.HasIndex(e => e.ExecutiveDocumentNumber, "IX_Documents_ExecutiveDocumentNumber");

            entity.HasIndex(e => e.PersonId, "IX_Documents_PersonId");

            entity.Property(e => e.CoverLetterNumber).HasMaxLength(100);
            entity.Property(e => e.ExecutiveDocumentNumber).HasMaxLength(100);

            entity.HasIndex(e => e.RecipientPersonId);

            entity.ToTable("Documents", table =>
            {
                table.HasCheckConstraint(
                    "CK_Documents_Recipient",
                    "([ClaimantId] IS NOT NULL AND [RecipientPersonId] IS NULL) OR " +
                    "([ClaimantId] IS NULL AND [RecipientPersonId] IS NOT NULL)");
            });

            entity.HasOne(d => d.Claimant)
                .WithMany(p => p.Documents)
                .HasForeignKey(d => d.ClaimantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Documents_Claimants");

            entity.HasOne(d => d.RecipientPerson)
                .WithMany(p => p.RecipientDocuments)
                .HasForeignKey(d => d.RecipientPersonId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Documents_RecipientPerson");

            entity.HasOne(d => d.DocumentType).WithMany(p => p.Documents)
                .HasForeignKey(d => d.DocumentTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Documents_DocumentTypes");

            entity.HasOne(d => d.Person).WithMany(p => p.Documents)
                .HasForeignKey(d => d.PersonId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Documents_Person");

            entity.HasOne(d => d.Specialist).WithMany(p => p.Documents)
                .HasForeignKey(d => d.SpecialistId)
                .HasConstraintName("FK_Documents_Specialists");

            entity.HasOne(d => d.Status).WithMany(p => p.Documents)
                .HasForeignKey(d => d.StatusId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Documents_Statuses");
            entity.HasOne(e => e.Direction)
                .WithMany(e => e.Documents)
                .HasForeignKey(e => e.DirectionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Documents_DocumentDirection");
        });

        modelBuilder.Entity<DocumentComment>(entity =>
        {
            entity.HasKey(e => e.CommentId).HasName("PK__Document__C3B4DFCA26CFBA60");

            entity.HasIndex(e => e.DocumentId, "IX_DocumentComments_DocumentId");

            entity.Property(e => e.CommentDate).HasDefaultValueSql("(getdate())", "DF_DocumentComments_CommentDate");

            entity.HasOne(d => d.Document).WithMany(p => p.DocumentComments)
                .HasForeignKey(d => d.DocumentId)
                .HasConstraintName("FK_DocumentComments_Documents");
        });

        modelBuilder.Entity<DocumentStatusHistory>(entity =>
        {
            entity.HasKey(e => e.HistoryId).HasName("PK__Document__4D7B4ABD73950F62");

            entity.ToTable("DocumentStatusHistory");

            entity.Property(e => e.ChangeDate).HasDefaultValueSql("(getdate())", "DF_DocumentStatusHistory_ChangeDate");

            entity.HasOne(d => d.Document).WithMany(p => p.DocumentStatusHistories)
                .HasForeignKey(d => d.DocumentId)
                .HasConstraintName("FK_DocumentStatusHistory_Documents");

            entity.HasOne(d => d.Status).WithMany(p => p.DocumentStatusHistories)
                .HasForeignKey(d => d.StatusId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DocumentStatusHistory_Statuses");
        });

        modelBuilder.Entity<DocumentType>(entity =>
        {
            entity.HasKey(e => e.DocumentTypeId).HasName("PK__Document__DBA390E1F7C1AA79");

            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<ImportedPayment>(entity =>
        {
            entity.HasKey(e => e.ImportId).HasName("PK__Imported__869767EADA70B2BB");

            entity.HasIndex(e => e.DocumentNumber, "IX_ImportedPayments_DocumentNumber");

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Claimant).HasMaxLength(300);
            entity.Property(e => e.DocumentNumber).HasMaxLength(100);
            entity.Property(e => e.FullName).HasMaxLength(200);
            entity.Property(e => e.ImportDate).HasDefaultValueSql("(getdate())", "DF_ImportedPayments_ImportDate");
        });

        modelBuilder.Entity<Person>(entity =>
        {
            entity.ToTable("Person");

            entity.HasIndex(e => e.AddressId, "IX_Person_AddressId");

            entity.HasIndex(e => e.LIK, "IX_Person_LIK")
                .IsUnique()
                .HasFilter("([LIK] IS NOT NULL)");

            entity.Property(e => e.FirstName).HasMaxLength(100);
            entity.Property(e => e.LIK).HasMaxLength(20);
            entity.Property(e => e.LastName).HasMaxLength(100);
            entity.Property(e => e.MiddleName).HasMaxLength(100);

            entity.HasOne(d => d.Address).WithMany(p => p.People)
                .HasForeignKey(d => d.AddressId)
                .HasConstraintName("FK_Person_Address");
        });

        modelBuilder.Entity<ProceedingDocument>(entity =>
        {
            entity.HasKey(e => e.DocumentId).HasName("PK__Proceedi__1ABEEF0FE543B959");

            entity.Property(e => e.DocumentId).ValueGeneratedNever();
            entity.Property(e => e.ProceedingNumber).HasMaxLength(100);
            entity.Property(e => e.RetentionAmount).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Document).WithOne(p => p.ProceedingDocument)
                .HasForeignKey<ProceedingDocument>(d => d.DocumentId)
                .HasConstraintName("FK_ProceedingDocuments_Documents");
        });

        modelBuilder.Entity<ProceedingFee>(entity =>
        {
            entity.HasKey(e => e.FeeId).HasName("PK__Proceedi__B387B22927ED559E");

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Comment).HasMaxLength(300);

            entity.HasOne(d => d.Document).WithMany(p => p.ProceedingFees)
                .HasForeignKey(d => d.DocumentId)
                .HasConstraintName("FK_ProceedingFees_ProceedingDocuments");
        });

        modelBuilder.Entity<Selsovet>(entity =>
        {
            entity.HasKey(e => e.key_selsovet).HasName("PK_selsovet");

            entity.ToTable("Selsovet");

            entity.Property(e => e.selsovet).HasMaxLength(50);
        });

        modelBuilder.Entity<Specialist>(entity =>
        {
            entity.HasKey(e => e.SpecialistId).HasName("PK__Speciali__7092086E3DF3B492");

            entity.Property(e => e.FullName).HasMaxLength(200);
        });

        modelBuilder.Entity<Status>(entity =>
        {
            entity.HasKey(e => e.StatusId).HasName("PK__Statuses__C8EE206330605E69");

            entity.Property(e => e.Name).HasMaxLength(100);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}