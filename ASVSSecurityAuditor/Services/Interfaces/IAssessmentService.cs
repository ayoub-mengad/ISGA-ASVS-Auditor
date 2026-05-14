using ASVSSecurityAuditor.Models.DTOs;
using ASVSSecurityAuditor.Models.Entities;

namespace ASVSSecurityAuditor.Services.Interfaces;

public interface IAssessmentService
{
    Task<Assessment> CreateAssessmentAsync(CreateAssessmentDto dto, string userId);
    Task<AssessmentDetailDto?> GetAssessmentDetailAsync(int id);
    Task UpdateResultAsync(int assessmentId, int requirementId, ComplianceStatus status, string? notes, string? evidence, string userId);
    Task<ComplianceReportDto> GenerateReportAsync(int assessmentId);
    Task CompleteAssessmentAsync(int assessmentId);
    Task<(IEnumerable<Assessment> Items, int Total)> GetPagedAsync(int page, int pageSize, string? userId = null);
}
