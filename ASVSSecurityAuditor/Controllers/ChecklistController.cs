using ASVSSecurityAuditor.Models.ViewModels;
using ASVSSecurityAuditor.Repositories.Interfaces;
using ASVSSecurityAuditor.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ASVSSecurityAuditor.Controllers;

public class ChecklistController(
    IAsvsRepository asvsRepo,
    IAiAssistantService aiService) : Controller
{
    public async Task<IActionResult> Index(
        string? search = null, int? chapterId = null, int? level = null, int page = 1)
    {
        const int pageSize = 20;
        var (items, total) = await asvsRepo.GetPagedRequirementsAsync(page, pageSize, search, chapterId, level);
        var chapters = await asvsRepo.GetChaptersWithRequirementsAsync();

        var vm = new ChecklistViewModel
        {
            Requirements = items.ToList(),
            Chapters = chapters.ToList(),
            SearchTerm = search,
            SelectedChapterId = chapterId,
            SelectedLevel = level,
            CurrentPage = page,
            TotalPages = (int)Math.Ceiling((double)total / pageSize),
            TotalCount = total
        };
        return View(vm);
    }

    public async Task<IActionResult> Detail(string id)
    {
        var requirement = await asvsRepo.GetRequirementByIdAsync(id);
        if (requirement is null) return NotFound();

        var vm = new RequirementDetailViewModel { Requirement = requirement };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> GetAiExplanation([FromBody] AiRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RequirementId))
            return BadRequest("RequirementId is required.");

        var requirement = await asvsRepo.GetRequirementByIdAsync(request.RequirementId);
        if (requirement is null) return NotFound();

        var explanation = await aiService.ExplainRequirementAsync(
            requirement.RequirementId, requirement.Description);

        return Ok(new { explanation });
    }

    [HttpPost]
    public async Task<IActionResult> GetRemediation([FromBody] AiRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RequirementId))
            return BadRequest("RequirementId is required.");

        var requirement = await asvsRepo.GetRequirementByIdAsync(request.RequirementId);
        if (requirement is null) return NotFound();

        var guidance = await aiService.GetRemediationGuidanceAsync(
            requirement.RequirementId, requirement.Description, request.Context);

        return Ok(new { guidance });
    }
}

public class AiRequest
{
    public string RequirementId { get; set; } = string.Empty;
    public string? Context { get; set; }
}
