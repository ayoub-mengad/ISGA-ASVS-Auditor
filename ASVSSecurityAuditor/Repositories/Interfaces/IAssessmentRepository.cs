using ASVSSecurityAuditor.Models.Entities;

namespace ASVSSecurityAuditor.Repositories.Interfaces;

public interface IAssessmentRepository
{
    Task<Assessment?> GetByIdWithResultsAsync(int id);
    Task<IEnumerable<Assessment>> GetByUserAsync(string userId);
    Task<(IEnumerable<Assessment> Items, int Total)> GetPagedAsync(int page, int pageSize, string? userId = null);
    Task<Assessment> CreateAsync(Assessment assessment);
    Task UpdateAsync(Assessment assessment);
    Task<AssessmentResult?> GetResultAsync(int assessmentId, int requirementId);
    Task UpsertResultAsync(AssessmentResult result);
    Task<IEnumerable<AssessmentResult>> GetResultsByAssessmentAsync(int assessmentId);
    Task<Dictionary<int, ComplianceStatus>> GetResultStatusMapAsync(int assessmentId);
    Task InitializeResultsAsync(int assessmentId, IEnumerable<int> requirementIds);
}
