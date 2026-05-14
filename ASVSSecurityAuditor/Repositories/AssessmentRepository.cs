using ASVSSecurityAuditor.Data;
using ASVSSecurityAuditor.Models.Entities;
using ASVSSecurityAuditor.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ASVSSecurityAuditor.Repositories;

public class AssessmentRepository(ApplicationDbContext context) : IAssessmentRepository
{
    private readonly ApplicationDbContext _context = context;

    public async Task<Assessment?> GetByIdWithResultsAsync(int id) =>
        await _context.Assessments
            .Include(a => a.CreatedBy)
            .Include(a => a.Results)
                .ThenInclude(r => r.Requirement)
                    .ThenInclude(req => req.Chapter)
            .FirstOrDefaultAsync(a => a.Id == id);

    public async Task<IEnumerable<Assessment>> GetByUserAsync(string userId) =>
        await _context.Assessments
            .Where(a => a.CreatedByUserId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

    public async Task<(IEnumerable<Assessment> Items, int Total)> GetPagedAsync(
        int page, int pageSize, string? userId = null)
    {
        var query = _context.Assessments
            .Include(a => a.CreatedBy)
            .AsQueryable();

        if (!string.IsNullOrEmpty(userId))
            query = query.Where(a => a.CreatedByUserId == userId);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<Assessment> CreateAsync(Assessment assessment)
    {
        await _context.Assessments.AddAsync(assessment);
        await _context.SaveChangesAsync();
        return assessment;
    }

    public async Task UpdateAsync(Assessment assessment)
    {
        _context.Assessments.Update(assessment);
        await _context.SaveChangesAsync();
    }

    public async Task<AssessmentResult?> GetResultAsync(int assessmentId, int requirementId) =>
        await _context.AssessmentResults
            .FirstOrDefaultAsync(r => r.AssessmentId == assessmentId && r.RequirementId == requirementId);

    public async Task UpsertResultAsync(AssessmentResult result)
    {
        var existing = await GetResultAsync(result.AssessmentId, result.RequirementId);
        if (existing is null)
        {
            await _context.AssessmentResults.AddAsync(result);
        }
        else
        {
            existing.Status = result.Status;
            existing.Notes = result.Notes;
            existing.Evidence = result.Evidence;
            existing.RiskScore = result.RiskScore;
            existing.ReviewedByUserId = result.ReviewedByUserId;
            existing.UpdatedAt = DateTime.UtcNow;
            _context.AssessmentResults.Update(existing);
        }
        await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<AssessmentResult>> GetResultsByAssessmentAsync(int assessmentId) =>
        await _context.AssessmentResults
            .Include(r => r.Requirement)
                .ThenInclude(req => req.Chapter)
            .Where(r => r.AssessmentId == assessmentId)
            .ToListAsync();

    public async Task<Dictionary<int, ComplianceStatus>> GetResultStatusMapAsync(int assessmentId) =>
        await _context.AssessmentResults
            .Where(r => r.AssessmentId == assessmentId)
            .ToDictionaryAsync(r => r.RequirementId, r => r.Status);

    public async Task InitializeResultsAsync(int assessmentId, IEnumerable<int> requirementIds)
    {
        var existing = await _context.AssessmentResults
            .Where(r => r.AssessmentId == assessmentId)
            .Select(r => r.RequirementId)
            .ToHashSetAsync();

        var toAdd = requirementIds
            .Where(id => !existing.Contains(id))
            .Select(id => new AssessmentResult
            {
                AssessmentId = assessmentId,
                RequirementId = id,
                Status = ComplianceStatus.Pending,
                CreatedAt = DateTime.UtcNow
            });

        await _context.AssessmentResults.AddRangeAsync(toAdd);
        await _context.SaveChangesAsync();
    }
}
