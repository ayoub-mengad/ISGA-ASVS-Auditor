using ASVSSecurityAuditor.Models.Entities;

namespace ASVSSecurityAuditor.Models.ViewModels;

public class DashboardViewModel
{
    public int TotalRequirements { get; set; }
    public int TotalChapters { get; set; }
    public int TotalAssessments { get; set; }
    public int ActiveAssessments { get; set; }
    public int TotalImports { get; set; }
    public double AverageComplianceRate { get; set; }
    public List<RecentAssessmentDto> RecentAssessments { get; set; } = [];
    public List<AuditLog> RecentActivity { get; set; } = [];
    public List<ChartDataPoint> ChapterComplianceData { get; set; } = [];
    public List<ChartDataPoint> StatusDistribution { get; set; } = [];
}

public class RecentAssessmentDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? OrganizationName { get; set; }
    public AssessmentStatus Status { get; set; }
    public int SecurityScore { get; set; }
    public double ComplianceRate { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
}

public class ChartDataPoint
{
    public string Label { get; set; } = string.Empty;
    public double Value { get; set; }
    public string? Color { get; set; }
}
