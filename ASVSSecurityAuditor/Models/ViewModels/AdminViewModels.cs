using ASVSSecurityAuditor.Models.Entities;

namespace ASVSSecurityAuditor.Models.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalRequirements { get; set; }
    public int TotalChapters { get; set; }
    public int TotalUsers { get; set; }
    public int TotalAssessments { get; set; }
    public int TotalImports { get; set; }
    public List<ImportedFile> RecentImports { get; set; } = [];
    public List<AuditLog> RecentLogs { get; set; } = [];
}

public class ImportViewModel
{
    public List<ImportedFile> ImportHistory { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
    public ImportResultInfo? LastResult { get; set; }
}

public class ImportResultInfo
{
    public int RequirementsImported { get; set; }
    public int ChaptersImported { get; set; }
    public int RequirementsSkipped { get; set; }
    public int RecordsFailed { get; set; }
    public List<string> Warnings { get; set; } = [];
}

public class UserManagementViewModel
{
    public List<UserProfileWithRoles> Users { get; set; } = [];
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
}

public class UserProfileWithRoles
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Organization { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public IList<string> Roles { get; set; } = [];
}
