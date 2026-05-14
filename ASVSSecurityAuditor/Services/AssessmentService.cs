using ASVSSecurityAuditor.Data;
using ASVSSecurityAuditor.Models.DTOs;
using ASVSSecurityAuditor.Models.Entities;
using ASVSSecurityAuditor.Repositories.Interfaces;
using ASVSSecurityAuditor.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ASVSSecurityAuditor.Services;

public class AssessmentService(
    IAssessmentRepository assessmentRepo,
    ApplicationDbContext context,
    IAuditService auditService) : IAssessmentService
{
    public async Task<Assessment> CreateAssessmentAsync(CreateAssessmentDto dto, string userId)
    {
        var assessment = new Assessment
        {
            Name = dto.Name,
            Description = dto.Description,
            OrganizationName = dto.OrganizationName,
            ApplicationName = dto.ApplicationName,
            TargetAsvsLevel = dto.TargetAsvsLevel,
            Status = AssessmentStatus.Draft,
            CreatedByUserId = userId
        };

        assessment = await assessmentRepo.CreateAsync(assessment);

        var requirementIds = await context.AsvsRequirements
            .Where(r => r.IsActive && r.AsvsLevel <= dto.TargetAsvsLevel)
            .Select(r => r.Id)
            .ToListAsync();

        await assessmentRepo.InitializeResultsAsync(assessment.Id, requirementIds);

        assessment.Status = AssessmentStatus.InProgress;
        await assessmentRepo.UpdateAsync(assessment);

        await auditService.LogAsync(AuditAction.Create, nameof(Assessment), assessment.Id,
            $"Created assessment: {dto.Name}", userId);

        return assessment;
    }

    public async Task<AssessmentDetailDto?> GetAssessmentDetailAsync(int id)
    {
        var assessment = await assessmentRepo.GetByIdWithResultsAsync(id);
        if (assessment is null) return null;

        var chapterGroups = assessment.Results
            .GroupBy(r => r.Requirement.Chapter)
            .OrderBy(g => g.Key.DisplayOrder);

        var dto = new AssessmentDetailDto
        {
            Id = assessment.Id,
            Name = assessment.Name,
            Description = assessment.Description,
            OrganizationName = assessment.OrganizationName,
            ApplicationName = assessment.ApplicationName,
            TargetAsvsLevel = assessment.TargetAsvsLevel,
            Status = assessment.Status,
            CreatedAt = assessment.CreatedAt,
            CreatedByName = assessment.CreatedBy?.FullName ?? "Unknown",
            TotalRequirements = assessment.Results.Count,
            CompletedRequirements = assessment.Results.Count(r => r.Status != ComplianceStatus.Pending)
        };

        foreach (var group in chapterGroups)
        {
            var chapterDto = new ChapterResultDto
            {
                ChapterId = group.Key.Id,
                ChapterNumber = group.Key.ChapterNumber,
                ChapterName = group.Key.Name
            };

            foreach (var result in group.OrderBy(r => r.Requirement.DisplayOrder))
            {
                chapterDto.Requirements.Add(new RequirementResultDto
                {
                    ResultId = result.Id,
                    RequirementId = result.RequirementId,
                    RequirementCode = result.Requirement.RequirementId,
                    Name = result.Requirement.Name,
                    Description = result.Requirement.Description,
                    AsvsLevel = result.Requirement.AsvsLevel,
                    CweId = result.Requirement.CweId,
                    Status = result.Status,
                    Notes = result.Notes,
                    Evidence = result.Evidence,
                    RiskScore = result.RiskScore
                });
            }
            dto.ChapterResults.Add(chapterDto);
        }

        return dto;
    }

    public async Task UpdateResultAsync(int assessmentId, int requirementId,
        ComplianceStatus status, string? notes, string? evidence, string userId)
    {
        var result = new AssessmentResult
        {
            AssessmentId = assessmentId,
            RequirementId = requirementId,
            Status = status,
            Notes = notes,
            Evidence = evidence,
            ReviewedByUserId = userId,
            UpdatedAt = DateTime.UtcNow
        };
        await assessmentRepo.UpsertResultAsync(result);

        await auditService.LogAsync(AuditAction.Update, nameof(AssessmentResult), assessmentId,
            $"Updated requirement {requirementId} to {status}", userId);
    }

    public async Task<ComplianceReportDto> GenerateReportAsync(int assessmentId)
    {
        var assessment = await assessmentRepo.GetByIdWithResultsAsync(assessmentId);
        if (assessment is null) throw new InvalidOperationException("Assessment not found");

        var report = new ComplianceReportDto
        {
            AssessmentId = assessment.Id,
            AssessmentName = assessment.Name,
            OrganizationName = assessment.OrganizationName,
            ApplicationName = assessment.ApplicationName,
            TargetAsvsLevel = assessment.TargetAsvsLevel,
            GeneratedByName = assessment.CreatedBy?.FullName ?? "Unknown",
            TotalRequirements = assessment.Results.Count,
            ValidCount = assessment.Results.Count(r => r.Status == ComplianceStatus.Valid),
            NotValidCount = assessment.Results.Count(r => r.Status == ComplianceStatus.NotValid),
            NotApplicableCount = assessment.Results.Count(r => r.Status == ComplianceStatus.NotApplicable),
            PendingCount = assessment.Results.Count(r => r.Status == ComplianceStatus.Pending)
        };

        var chapterGroups = assessment.Results
            .GroupBy(r => r.Requirement.Chapter)
            .OrderBy(g => g.Key.DisplayOrder);

        foreach (var group in chapterGroups)
        {
            var total = group.Count();
            var valid = group.Count(r => r.Status == ComplianceStatus.Valid);
            var notApplicable = group.Count(r => r.Status == ComplianceStatus.NotApplicable);
            var complianceRate = total == 0 ? 0 : (double)(valid + notApplicable) / total * 100;

            var chapterReport = new ChapterReportDto
            {
                ChapterNumber = group.Key.ChapterNumber,
                ChapterName = group.Key.Name,
                TotalRequirements = total,
                ValidCount = valid,
                NotValidCount = group.Count(r => r.Status == ComplianceStatus.NotValid),
                NotApplicableCount = notApplicable,
                PendingCount = group.Count(r => r.Status == ComplianceStatus.Pending),
                ComplianceRate = complianceRate,
                RiskLevel = complianceRate >= 80 ? "Low" : complianceRate >= 60 ? "Medium" : "High"
            };
            report.ChapterReports.Add(chapterReport);

            if (complianceRate < 60)
            {
                report.WeakAreas.Add(new WeakAreaDto
                {
                    ChapterNumber = group.Key.ChapterNumber,
                    ChapterName = group.Key.Name,
                    ComplianceRate = complianceRate,
                    FailedCount = chapterReport.NotValidCount,
                    Severity = complianceRate < 30 ? "Critical" : "High"
                });
            }
        }

        report.WeakAreas = [.. report.WeakAreas.OrderBy(w => w.ComplianceRate)];
        GenerateRecommendations(report);

        return report;
    }

    public async Task CompleteAssessmentAsync(int assessmentId)
    {
        var assessment = await assessmentRepo.GetByIdWithResultsAsync(assessmentId);
        if (assessment is null) return;

        assessment.Status = AssessmentStatus.Completed;
        assessment.CompletedAt = DateTime.UtcNow;
        assessment.UpdatedAt = DateTime.UtcNow;
        await assessmentRepo.UpdateAsync(assessment);
    }

    public Task<(IEnumerable<Assessment> Items, int Total)> GetPagedAsync(int page, int pageSize, string? userId = null) =>
        assessmentRepo.GetPagedAsync(page, pageSize, userId);

    private static void GenerateRecommendations(ComplianceReportDto report)
    {
        if (report.SecurityScore < 60)
            report.Recommendations.Add("Conduct a comprehensive security review and implement an immediate remediation plan.");
        if (report.NotValidCount > 0)
            report.Recommendations.Add($"Address {report.NotValidCount} non-compliant requirements, focusing on critical controls first.");
        if (report.PendingCount > 0)
            report.Recommendations.Add($"Complete the evaluation of {report.PendingCount} pending requirements.");
        foreach (var weak in report.WeakAreas.Take(3))
            report.Recommendations.Add($"Prioritize remediation in {weak.ChapterName} ({weak.ComplianceRate:F0}% compliant).");
    }
}
