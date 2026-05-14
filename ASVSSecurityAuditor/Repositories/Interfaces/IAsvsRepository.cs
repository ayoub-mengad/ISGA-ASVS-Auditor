using ASVSSecurityAuditor.Models.Entities;

namespace ASVSSecurityAuditor.Repositories.Interfaces;

public interface IAsvsRepository
{
    Task<IEnumerable<AsvsChapter>> GetChaptersWithRequirementsAsync();
    Task<AsvsChapter?> GetChapterByNumberAsync(string chapterNumber);
    Task<AsvsRequirement?> GetRequirementByIdAsync(string requirementId);
    Task<IEnumerable<AsvsRequirement>> GetRequirementsByChapterAsync(int chapterId);
    Task<(IEnumerable<AsvsRequirement> Items, int Total)> GetPagedRequirementsAsync(
        int page, int pageSize, string? search = null, int? chapterId = null, int? level = null);
    Task BulkInsertChaptersAsync(IEnumerable<AsvsChapter> chapters);
    Task BulkInsertRequirementsAsync(IEnumerable<AsvsRequirement> requirements);
    Task<bool> RequirementExistsAsync(string requirementId);
    Task<Dictionary<string, int>> GetChapterIdMapAsync();
    IQueryable<AsvsRequirement> Query();
}
