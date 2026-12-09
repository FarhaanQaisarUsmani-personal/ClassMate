using ClassMate_API.Identity;
using ClassMate_API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClassMate_API.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Institution> Institutions { get; set; }
    public DbSet<InstitutionEmailDomain> InstitutionEmailDomains { get; set; }
    public DbSet<Semester> Semesters { get; set; }
    public DbSet<Course> Courses { get; set; }
    public DbSet<Enrollment> Enrollments { get; set; }
    public DbSet<Conversation> Conversations { get; set; }
    public DbSet<ConversationParticipant> ConversationParticipants { get; set; }
    public DbSet<Message> Messages { get; set; }
    public DbSet<Deadline> Deadlines { get; set; }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Institution>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Institution>().Property(x => x.Name).UseCollation("NOCASE");
        b.Entity<Institution>().ToTable(t => t.HasCheckConstraint("CK_Institution_Limit", "MaxCourseEnrollment BETWEEN 1 AND 50"));
        b.Entity<InstitutionEmailDomain>().HasIndex(x => x.Domain).IsUnique();
        b.Entity<InstitutionEmailDomain>().Property(x => x.Domain).UseCollation("NOCASE");
        b.Entity<InstitutionEmailDomain>().ToTable(t => t.HasCheckConstraint("CK_Domain_Format",
            "Domain COLLATE BINARY = lower(trim(Domain)) AND instr(Domain, '.') > 1 AND instr(Domain, '@') = 0 AND instr(Domain, ' ') = 0"));
        b.Entity<InstitutionEmailDomain>().HasOne(x => x.Institution).WithMany(x => x.EmailDomains).HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ApplicationUser>().HasOne(x => x.Institution).WithMany(x => x.Users).HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ApplicationUser>().HasAlternateKey(x => new { x.Id, x.InstitutionId });
        b.Entity<Semester>().HasOne(x => x.Institution).WithMany(x => x.Semesters).HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Semester>().HasAlternateKey(x => new { x.Id, x.InstitutionId });
        b.Entity<Semester>().Property(x => x.Name).UseCollation("NOCASE");
        b.Entity<Semester>().HasIndex(x => new { x.InstitutionId, x.Name }).IsUnique();
        b.Entity<Semester>().ToTable(t => t.HasCheckConstraint("CK_Semester_Dates", "EndDate >= StartDate"));
        b.Entity<Course>().HasOne(x => x.Institution).WithMany(x => x.Courses).HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        // Composite foreign keys prevent mixing institutions or semesters, even outside the API.
        b.Entity<Course>().HasOne(x => x.Semester).WithMany(x => x.Courses)
            .HasForeignKey(x => new { x.SemesterId, x.InstitutionId }).HasPrincipalKey(x => new { x.Id, x.InstitutionId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Course>().HasAlternateKey(x => new { x.Id, x.SemesterId, x.InstitutionId });
        b.Entity<Course>().HasAlternateKey(x => new { x.Id, x.InstitutionId });
        b.Entity<Course>().Property(x => x.Code).UseCollation("NOCASE");
        b.Entity<Course>().HasIndex(x => new { x.InstitutionId, x.SemesterId, x.Code }).IsUnique();
        b.Entity<Enrollment>().HasKey(x => new { x.UserId, x.CourseId });
        b.Entity<Enrollment>().HasOne(x => x.User).WithMany(x => x.Enrollments)
            .HasForeignKey(x => new { x.UserId, x.InstitutionId }).HasPrincipalKey(x => new { x.Id, x.InstitutionId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Enrollment>().HasOne(x => x.Course).WithMany(x => x.Enrollments)
            .HasForeignKey(x => new { x.CourseId, x.SemesterId, x.InstitutionId }).HasPrincipalKey(x => new { x.Id, x.SemesterId, x.InstitutionId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Conversation>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Conversation>().HasAlternateKey(x => new { x.Id, x.InstitutionId });
        b.Entity<Conversation>().HasOne(x => x.Course).WithMany(x => x.Conversations)
            .HasForeignKey(x => new { x.CourseId, x.InstitutionId }).HasPrincipalKey(x => new { x.Id, x.InstitutionId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Conversation>().HasIndex(x => x.CourseId).IsUnique().HasFilter(@"""IsDefaultCourseChat"" = 1");
        b.Entity<ConversationParticipant>().HasKey(x => new { x.ConversationId, x.UserId });
        b.Entity<ConversationParticipant>().HasOne(x => x.Conversation).WithMany(x => x.Participants)
            .HasForeignKey(x => new { x.ConversationId, x.InstitutionId }).HasPrincipalKey(x => new { x.Id, x.InstitutionId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ConversationParticipant>().HasOne(x => x.User).WithMany(x => x.ConversationParticipants)
            .HasForeignKey(x => new { x.UserId, x.InstitutionId }).HasPrincipalKey(x => new { x.Id, x.InstitutionId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Message>().HasOne(x => x.Conversation).WithMany(x => x.Messages).HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Restrict);
        // A message author must be a participant. Artem owns further chat authorization.
        b.Entity<Message>().HasOne(x => x.Sender).WithMany(x => x.Messages)
            .HasForeignKey(x => new { x.ConversationId, x.SenderId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Deadline>().HasOne(x => x.Owner).WithMany(x => x.Deadlines)
            .HasForeignKey(x => new { x.OwnerId, x.InstitutionId }).HasPrincipalKey(x => new { x.Id, x.InstitutionId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Deadline>().HasOne(x => x.Semester).WithMany(x => x.Deadlines)
            .HasForeignKey(x => new { x.SemesterId, x.InstitutionId }).HasPrincipalKey(x => new { x.Id, x.InstitutionId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Deadline>().HasOne(x => x.Course).WithMany(x => x.Deadlines)
            .HasForeignKey(x => new { x.CourseId, x.SemesterId, x.InstitutionId }).HasPrincipalKey(x => new { x.Id, x.SemesterId, x.InstitutionId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Deadline>().HasIndex(x => new { x.OwnerId, x.SemesterId });
        b.Entity<Deadline>().HasIndex(x => new { x.CourseId, x.SemesterId });

        // SQLite ignores StringLength as a storage limit. Keep explicit database checks as a final guard.
        b.Entity<Institution>().ToTable(t => t.HasCheckConstraint("CK_Institution_Name", @"length(""Name"") <= 150 AND length(trim(""Name"")) > 0"));
        b.Entity<InstitutionEmailDomain>().ToTable(t => t.HasCheckConstraint("CK_InstitutionEmailDomain_Domain", @"length(""Domain"") <= 253 AND length(trim(""Domain"")) > 0"));
        b.Entity<Semester>().ToTable(t => t.HasCheckConstraint("CK_Semester_Name", @"length(""Name"") <= 80 AND length(trim(""Name"")) > 0"));
        b.Entity<Course>().ToTable(t => t.HasCheckConstraint("CK_Course_Code", @"length(""Code"") <= 30 AND length(trim(""Code"")) > 0"));
        b.Entity<Course>().ToTable(t => t.HasCheckConstraint("CK_Course_Title", @"length(""Title"") <= 150 AND length(trim(""Title"")) > 0"));
        b.Entity<Conversation>().ToTable(t => t.HasCheckConstraint("CK_Conversation_Title", @"length(""Title"") <= 150 AND length(trim(""Title"")) > 0"));
        b.Entity<Message>().ToTable(t => t.HasCheckConstraint("CK_Message_Body", @"length(""Body"") <= 4000 AND length(trim(""Body"")) > 0"));
        b.Entity<Deadline>().ToTable(t => t.HasCheckConstraint("CK_Deadline_Title", @"length(""Title"") <= 150 AND length(trim(""Title"")) > 0"));
        b.Entity<Deadline>().ToTable(t => t.HasCheckConstraint("CK_Deadline_Description", @"length(""Description"") <= 2000"));

        // Identity's default cascades are restricted too; Farhaan must define explicit account-deletion workflows.
        b.Entity<IdentityUserClaim<string>>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<IdentityUserLogin<string>>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<IdentityUserToken<string>>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<IdentityUserRole<string>>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<IdentityUserRole<string>>().HasOne<IdentityRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<IdentityRoleClaim<string>>().HasOne<IdentityRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);

        // SQLite stores DateTime without its Kind. Restore UTC when values are read.
        var utc = new ValueConverter<DateTime, DateTime>(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        b.Entity<Enrollment>().Property(x => x.CreatedAtUtc).HasConversion(utc);
        b.Entity<Conversation>().Property(x => x.CreatedAtUtc).HasConversion(utc);
        b.Entity<ConversationParticipant>().Property(x => x.JoinedAtUtc).HasConversion(utc);
        b.Entity<Message>().Property(x => x.CreatedAtUtc).HasConversion(utc);
        b.Entity<Deadline>().Property(x => x.DueAtUtc).HasConversion(utc);
        b.Entity<Deadline>().Property(x => x.CreatedAtUtc).HasConversion(utc);
        b.Entity<Deadline>().Property(x => x.UpdatedAtUtc).HasConversion(utc);
        DemoData.Configure(b);
    }

    private static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new System.ComponentModel.DataAnnotations.ValidationException("Timestamps must be UTC.");
        }
    }

    private void ValidateUtc()
    {
        foreach (var entry in ChangeTracker.Entries<Enrollment>())
        {
            if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
            {
                EnsureUtc(entry.Entity.CreatedAtUtc);
            }
        }
        foreach (var entry in ChangeTracker.Entries<Conversation>())
        {
            if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
            {
                EnsureUtc(entry.Entity.CreatedAtUtc);
            }
        }
        foreach (var entry in ChangeTracker.Entries<ConversationParticipant>())
        {
            if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
            {
                EnsureUtc(entry.Entity.JoinedAtUtc);
            }
        }
        foreach (var entry in ChangeTracker.Entries<Message>())
        {
            if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
            {
                EnsureUtc(entry.Entity.CreatedAtUtc);
            }
        }
        foreach (var entry in ChangeTracker.Entries<Deadline>())
        {
            if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
            {
                EnsureUtc(entry.Entity.DueAtUtc);
                EnsureUtc(entry.Entity.CreatedAtUtc);
                EnsureUtc(entry.Entity.UpdatedAtUtc);
            }
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ValidateUtc();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ValidateUtc();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
