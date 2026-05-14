using ASVSSecurityAuditor.Models.DTOs;
using ASVSSecurityAuditor.Models.Entities;
using ASVSSecurityAuditor.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ASVSSecurityAuditor.Controllers;

[Authorize]
public class AssessmentController(
    IAssessmentService assessmentService,
    IAiAssistantService aiService,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(int page = 1)
    {
        var user = await userManager.GetUserAsync(User);
        var isAdmin = User.IsInRole("Admin");
        var userId = isAdmin ? null : user?.Id;

        var (items, total) = await assessmentService.GetPagedAsync(page, 15, userId);
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling((double)total / 15);
        ViewBag.TotalCount = total;
        return View(items.ToList());
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateAssessmentDto());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAssessmentDto dto)
    {
        if (!ModelState.IsValid) return View(dto);

        var userId = userManager.GetUserId(User)!;
        var assessment = await assessmentService.CreateAssessmentAsync(dto, userId);
        TempData["Success"] = "Assessment created successfully.";
        return RedirectToAction(nameof(Conduct), new { id = assessment.Id });
    }

    public async Task<IActionResult> Conduct(int id, int? chapterId = null)
    {
        var detail = await assessmentService.GetAssessmentDetailAsync(id);
        if (detail is null) return NotFound();

        ViewBag.ActiveChapterId = chapterId ?? detail.ChapterResults.FirstOrDefault()?.ChapterId;
        return View(detail);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateResult([FromBody] UpdateResultRequest request)
    {
        if (!Enum.TryParse<ComplianceStatus>(request.Status, out var status))
            return BadRequest("Invalid status value.");

        var userId = userManager.GetUserId(User)!;
        await assessmentService.UpdateResultAsync(
            request.AssessmentId, request.RequirementId, status,
            request.Notes, request.Evidence, userId);

        return Ok(new { success = true });
    }

    public async Task<IActionResult> Report(int id)
    {
        var report = await assessmentService.GenerateReportAsync(id);
        return View(report);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        await assessmentService.CompleteAssessmentAsync(id);
        TempData["Success"] = "Assessment completed.";
        return RedirectToAction(nameof(Report), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> AskAi([FromBody] AiQuestionRequest request)
    {
        var answer = await aiService.AskQuestionAsync(request.Question, request.RequirementId);
        return Ok(new { answer });
    }
}

public class UpdateResultRequest
{
    public int AssessmentId { get; set; }
    public int RequirementId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string? Evidence { get; set; }
}

public class AiQuestionRequest
{
    public string Question { get; set; } = string.Empty;
    public string? RequirementId { get; set; }
}
