using ASVSSecurityAuditor.Models.Entities;

namespace ASVSSecurityAuditor.Models.DTOs;

public class ComplianceReportDto
{
    public int AssessmentId { get; set; }
    public string AssessmentName { get; set; } = string.Empty;
    public string? OrganizationName { get; set; }
    public string? ApplicationName { get; set; }
    public int TargetAsvsLevel { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public string GeneratedByName { get; set; } = string.Empty;

    public int TotalRequirements { get; set; }
    public int ValidCount { get; set; }
    public int NotValidCount { get; set; }
    public int NotApplicableCount { get; set; }
    public int PendingCount { get; set; }

    public double OverallComplianceRate =>
        TotalRequirements == 0 ? 0 :
        (double)(ValidCount + NotApplicableCount) / TotalRequirements * 100;

    public int SecurityScore => CalculateSecurityScore();
    public string MaturityLevel => GetMaturityLevel();
    public string RiskRating => GetRiskRating();

    public List<ChapterReportDto> ChapterReports { get; set; } = [];
    public List<WeakAreaDto> WeakAreas { get; set; } = [];
    public List<string> Recommendations { get; set; } = [];

    private int CalculateSecurityScore()
    {
        if (TotalRequirements == 0) return 0;
        var notApplicableAdjusted = TotalRequirements - NotApplicableCount;
        if (notApplicableAdjusted == 0) return 100;
        return (int)((double)ValidCount / notApplicableAdjusted * 100);
    }

    private string GetMaturityLevel() => SecurityScore switch
    {
        >= 90 => "Optimized",
        >= 75 => "Managed",
        >= 60 => "Defined",
        >= 40 => "Developing",
        >= 20 => "Initial",
        _ => "Non-existent"
    };

    private string GetRiskRating() => SecurityScore switch
    {
        >= 80 => "Low",
        >= 60 => "Medium",
        >= 40 => "High",
        _ => "Critical"
    };
}

public class ChapterReportDto
{
    public string ChapterNumber { get; set; } = string.Empty;
    public string ChapterName { get; set; } = string.Empty;
    public int TotalRequirements { get; set; }
    public int ValidCount { get; set; }
    public int NotValidCount { get; set; }
    public int NotApplicableCount { get; set; }
    public int PendingCount { get; set; }
    public double ComplianceRate { get; set; }
    public string RiskLevel { get; set; } = string.Empty;
}

public class WeakAreaDto
{
    public string ChapterNumber { get; set; } = string.Empty;
    public string ChapterName { get; set; } = string.Empty;
    public double ComplianceRate { get; set; }
    public int FailedCount { get; set; }
    public string Severity { get; set; } = "Medium";
}
