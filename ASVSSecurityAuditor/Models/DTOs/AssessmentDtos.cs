using ASVSSecurityAuditor.Models.Entities;

namespace ASVSSecurityAuditor.Models.DTOs;

public class CreateAssessmentDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? OrganizationName { get; set; }
    public string? ApplicationName { get; set; }
    public int TargetAsvsLevel { get; set; } = 1;
}

public class AssessmentDetailDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? OrganizationName { get; set; }
    public string? ApplicationName { get; set; }
    public int TargetAsvsLevel { get; set; }
    public AssessmentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public List<ChapterResultDto> ChapterResults { get; set; } = [];
    public int TotalRequirements { get; set; }
    public int CompletedRequirements { get; set; }
    public double CompletionPercentage => TotalRequirements == 0 ? 0 : (double)CompletedRequirements / TotalRequirements * 100;
}

public class ChapterResultDto
{
    public int ChapterId { get; set; }
    public string ChapterNumber { get; set; } = string.Empty;
    public string ChapterName { get; set; } = string.Empty;
    public List<RequirementResultDto> Requirements { get; set; } = [];
    public int TotalCount => Requirements.Count;
    public int ValidCount => Requirements.Count(r => r.Status == ComplianceStatus.Valid);
    public int NotValidCount => Requirements.Count(r => r.Status == ComplianceStatus.NotValid);
    public int NotApplicableCount => Requirements.Count(r => r.Status == ComplianceStatus.NotApplicable);
    public int PendingCount => Requirements.Count(r => r.Status == ComplianceStatus.Pending);
    public double ComplianceRate => TotalCount == 0 ? 0 :
        (double)(ValidCount + NotApplicableCount) / TotalCount * 100;
}

public class RequirementResultDto
{
    public int ResultId { get; set; }
    public int RequirementId { get; set; }
    public string RequirementCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int AsvsLevel { get; set; }
    public string? CweId { get; set; }
    public ComplianceStatus Status { get; set; }
    public string? Notes { get; set; }
    public string? Evidence { get; set; }
    public int? RiskScore { get; set; }
}
