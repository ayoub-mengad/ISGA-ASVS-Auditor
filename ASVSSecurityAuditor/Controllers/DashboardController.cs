using ASVSSecurityAuditor.Data;
using ASVSSecurityAuditor.Models.Entities;
using ASVSSecurityAuditor.Models.ViewModels;
using ASVSSecurityAuditor.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ASVSSecurityAuditor.Controllers;

[Authorize]
public class DashboardController(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    IAuditService auditService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var user = await userManager.GetUserAsync(User);
        var isAdmin = User.IsInRole("Admin");

        var assessmentsQuery = context.Assessments
            .Include(a => a.Results)
            .Include(a => a.CreatedBy)
            .AsQueryable();

        if (!isAdmin && user != null)
            assessmentsQuery = assessmentsQuery.Where(a => a.CreatedByUserId == user.Id);

        var assessments = await assessmentsQuery.OrderByDescending(a => a.CreatedAt).Take(10).ToListAsync();

        var recentAssessments = new List<RecentAssessmentDto>();
        foreach (var a in assessments)
        {
            var valid = a.Results.Count(r => r.Status == ComplianceStatus.Valid);
            var na = a.Results.Count(r => r.Status == ComplianceStatus.NotApplicable);
            var total = a.Results.Count;
            var notNa = total - na;
            var score = notNa == 0 ? 0 : (int)((double)valid / notNa * 100);
            var rate = total == 0 ? 0 : (double)(valid + na) / total * 100;

            recentAssessments.Add(new RecentAssessmentDto
            {
                Id = a.Id,
                Name = a.Name,
                OrganizationName = a.OrganizationName,
                Status = a.Status,
                SecurityScore = score,
                ComplianceRate = rate,
                CreatedAt = a.CreatedAt,
                CreatedByName = a.CreatedBy?.FullName ?? "Unknown"
            });
        }

        var vm = new DashboardViewModel
        {
            TotalRequirements = await context.AsvsRequirements.CountAsync(r => r.IsActive),
            TotalChapters = await context.AsvsChapters.CountAsync(c => c.IsActive),
            TotalAssessments = await assessmentsQuery.CountAsync(),
            ActiveAssessments = await assessmentsQuery.CountAsync(a => a.Status == AssessmentStatus.InProgress),
            TotalImports = isAdmin ? await context.ImportedFiles.CountAsync() : 0,
            AverageComplianceRate = recentAssessments.Any() ? recentAssessments.Average(a => a.ComplianceRate) : 0,
            RecentAssessments = recentAssessments,
            RecentActivity = (await auditService.GetRecentLogsAsync(8)).ToList(),
            ChapterComplianceData = await GetChapterComplianceDataAsync(),
            StatusDistribution = await GetStatusDistributionAsync(user?.Id, isAdmin)
        };

        return View(vm);
    }

    private async Task<List<ChartDataPoint>> GetChapterComplianceDataAsync()
    {
        var data = await context.AsvsChapters
            .Include(c => c.Requirements)
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new ChartDataPoint
            {
                Label = c.ChapterNumber,
                Value = c.Requirements.Count(r => r.IsActive)
            })
            .ToListAsync();
        return data;
    }

    private async Task<List<ChartDataPoint>> GetStatusDistributionAsync(string? userId, bool isAdmin)
    {
        var resultsQuery = context.AssessmentResults.AsQueryable();

        if (!isAdmin && !string.IsNullOrEmpty(userId))
            resultsQuery = resultsQuery.Where(r => r.Assessment.CreatedByUserId == userId);

        var counts = await resultsQuery
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        return
        [
            new ChartDataPoint { Label = "Valid", Value = counts.FirstOrDefault(c => c.Status == ComplianceStatus.Valid)?.Count ?? 0, Color = "#24a148" },
            new ChartDataPoint { Label = "Not Valid", Value = counts.FirstOrDefault(c => c.Status == ComplianceStatus.NotValid)?.Count ?? 0, Color = "#da1e28" },
            new ChartDataPoint { Label = "N/A", Value = counts.FirstOrDefault(c => c.Status == ComplianceStatus.NotApplicable)?.Count ?? 0, Color = "#8d8d8d" },
            new ChartDataPoint { Label = "Pending", Value = counts.FirstOrDefault(c => c.Status == ComplianceStatus.Pending)?.Count ?? 0, Color = "#f1c21b" }
        ];
    }
}
