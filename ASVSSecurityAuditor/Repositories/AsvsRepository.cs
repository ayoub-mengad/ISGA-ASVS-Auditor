using ASVSSecurityAuditor.Data;
using ASVSSecurityAuditor.Models.Entities;
using ASVSSecurityAuditor.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ASVSSecurityAuditor.Repositories;

public class AsvsRepository(ApplicationDbContext context) : IAsvsRepository
{
    private readonly ApplicationDbContext _context = context;

    public async Task<IEnumerable<AsvsChapter>> GetChaptersWithRequirementsAsync() =>
        await _context.AsvsChapters
            .Include(c => c.Requirements.Where(r => r.IsActive))
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();

    public async Task<AsvsChapter?> GetChapterByNumberAsync(string chapterNumber) =>
        await _context.AsvsChapters
            .Include(c => c.Requirements)
            .FirstOrDefaultAsync(c => c.ChapterNumber == chapterNumber);

    public async Task<AsvsRequirement?> GetRequirementByIdAsync(string requirementId) =>
        await _context.AsvsRequirements
            .Include(r => r.Chapter)
            .FirstOrDefaultAsync(r => r.RequirementId == requirementId);

    public async Task<IEnumerable<AsvsRequirement>> GetRequirementsByChapterAsync(int chapterId) =>
        await _context.AsvsRequirements
            .Where(r => r.ChapterId == chapterId && r.IsActive)
            .OrderBy(r => r.DisplayOrder)
            .ToListAsync();

    public async Task<(IEnumerable<AsvsRequirement> Items, int Total)> GetPagedRequirementsAsync(
        int page, int pageSize, string? search = null, int? chapterId = null, int? level = null)
    {
        var query = _context.AsvsRequirements
            .Include(r => r.Chapter)
            .Where(r => r.IsActive)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(r =>
                r.RequirementId.Contains(search) ||
                r.Name.Contains(search) ||
                r.Description.Contains(search));

        if (chapterId.HasValue)
            query = query.Where(r => r.ChapterId == chapterId.Value);

        if (level.HasValue)
            query = query.Where(r => r.AsvsLevel <= level.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(r => r.Chapter.DisplayOrder)
            .ThenBy(r => r.DisplayOrder)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task BulkInsertChaptersAsync(IEnumerable<AsvsChapter> chapters)
    {
        await _context.AsvsChapters.AddRangeAsync(chapters);
        await _context.SaveChangesAsync();
    }

    public async Task BulkInsertRequirementsAsync(IEnumerable<AsvsRequirement> requirements)
    {
        await _context.AsvsRequirements.AddRangeAsync(requirements);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> RequirementExistsAsync(string requirementId) =>
        await _context.AsvsRequirements.AnyAsync(r => r.RequirementId == requirementId);

    public async Task<Dictionary<string, int>> GetChapterIdMapAsync() =>
        await _context.AsvsChapters.ToDictionaryAsync(c => c.ChapterNumber, c => c.Id);

    public IQueryable<AsvsRequirement> Query() => _context.AsvsRequirements.AsQueryable();
}
