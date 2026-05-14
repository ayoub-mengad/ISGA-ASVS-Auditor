using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ASVSSecurityAuditor.Models.Entities;

public enum ComplianceStatus
{
    Pending,
    Valid,
    NotValid,
    NotApplicable
}

public class AssessmentResult
{
    public int Id { get; set; }

    public int AssessmentId { get; set; }

    [ForeignKey(nameof(AssessmentId))]
    public Assessment Assessment { get; set; } = null!;

    public int RequirementId { get; set; }

    [ForeignKey(nameof(RequirementId))]
    public AsvsRequirement Requirement { get; set; } = null!;

    public ComplianceStatus Status { get; set; } = ComplianceStatus.Pending;

    [MaxLength(2000)]
    public string? Notes { get; set; }

    [MaxLength(1000)]
    public string? Evidence { get; set; }

    public int? RiskScore { get; set; }

    public string? ReviewedByUserId { get; set; }

    [ForeignKey(nameof(ReviewedByUserId))]
    public ApplicationUser? ReviewedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}
