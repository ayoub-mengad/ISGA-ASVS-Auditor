using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ASVSSecurityAuditor.Models.Entities;

public enum AssessmentStatus
{
    Draft,
    InProgress,
    Completed,
    Archived
}

public class Assessment
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(200)]
    public string? OrganizationName { get; set; }

    [MaxLength(200)]
    public string? ApplicationName { get; set; }

    public int TargetAsvsLevel { get; set; } = 1;

    public AssessmentStatus Status { get; set; } = AssessmentStatus.Draft;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string CreatedByUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(CreatedByUserId))]
    public ApplicationUser? CreatedBy { get; set; }

    public ICollection<AssessmentResult> Results { get; set; } = new List<AssessmentResult>();
}
