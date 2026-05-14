using ASVSSecurityAuditor.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ASVSSecurityAuditor.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<AsvsChapter> AsvsChapters => Set<AsvsChapter>();
    public DbSet<AsvsRequirement> AsvsRequirements => Set<AsvsRequirement>();
    public DbSet<Assessment> Assessments => Set<Assessment>();
    public DbSet<AssessmentResult> AssessmentResults => Set<AssessmentResult>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ImportedFile> ImportedFiles => Set<ImportedFile>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AsvsChapter>(e =>
        {
            e.HasIndex(x => x.ChapterNumber).IsUnique();
        });

        builder.Entity<AsvsRequirement>(e =>
        {
            e.HasIndex(x => x.RequirementId).IsUnique();
            e.HasOne(x => x.Chapter)
             .WithMany(x => x.Requirements)
             .HasForeignKey(x => x.ChapterId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Assessment>(e =>
        {
            e.HasOne(x => x.CreatedBy)
             .WithMany(x => x.Assessments)
             .HasForeignKey(x => x.CreatedByUserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AssessmentResult>(e =>
        {
            e.HasIndex(x => new { x.AssessmentId, x.RequirementId }).IsUnique();
            e.HasOne(x => x.Assessment)
             .WithMany(x => x.Results)
             .HasForeignKey(x => x.AssessmentId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Requirement)
             .WithMany(x => x.AssessmentResults)
             .HasForeignKey(x => x.RequirementId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReviewedBy)
             .WithMany()
             .HasForeignKey(x => x.ReviewedByUserId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<AuditLog>(e =>
        {
            e.HasOne(x => x.User)
             .WithMany(x => x.AuditLogs)
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ImportedFile>(e =>
        {
            e.HasOne(x => x.ImportedBy)
             .WithMany()
             .HasForeignKey(x => x.ImportedByUserId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
