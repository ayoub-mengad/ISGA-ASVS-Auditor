using ASVSSecurityAuditor.Data;
using ASVSSecurityAuditor.Models.Entities;
using ASVSSecurityAuditor.Models.ViewModels;
using ASVSSecurityAuditor.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ASVSSecurityAuditor.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(
    ApplicationDbContext context,
    IAsvsImportService importService,
    IAuditService auditService,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var vm = new AdminDashboardViewModel
        {
            TotalRequirements = await context.AsvsRequirements.CountAsync(r => r.IsActive),
            TotalChapters = await context.AsvsChapters.CountAsync(),
            TotalUsers = await context.Users.CountAsync(),
            TotalAssessments = await context.Assessments.CountAsync(),
            TotalImports = await context.ImportedFiles.CountAsync(),
            RecentImports = await context.ImportedFiles
                .Include(f => f.ImportedBy)
                .OrderByDescending(f => f.CreatedAt)
                .Take(5)
                .ToListAsync(),
            RecentLogs = (await auditService.GetRecentLogsAsync(10)).ToList()
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Import()
    {
        var vm = new ImportViewModel
        {
            ImportHistory = await context.ImportedFiles
                .Include(f => f.ImportedBy)
                .OrderByDescending(f => f.CreatedAt)
                .Take(20)
                .ToListAsync()
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile csvFile)
    {
        if (csvFile is null || csvFile.Length == 0)
        {
            TempData["Error"] = "Please select a valid CSV or XLSX file.";
            return RedirectToAction(nameof(Import));
        }

        var ext = Path.GetExtension(csvFile.FileName).ToLowerInvariant();
        if (ext != ".csv" && ext != ".xlsx")
        {
            TempData["Error"] = "Only CSV and XLSX files are supported.";
            return RedirectToAction(nameof(Import));
        }

        var userId = userManager.GetUserId(User)!;
        using var stream = csvFile.OpenReadStream();

        var result = ext == ".xlsx"
            ? await importService.ImportFromXlsxAsync(stream, csvFile.FileName, userId)
            : await importService.ImportFromCsvAsync(stream, csvFile.FileName, userId);

        if (result.Success)
        {
            var msg = $"Import successful: {result.RequirementsImported} requirements imported";
            if (result.ChaptersImported > 0)   msg += $", {result.ChaptersImported} chapters created";
            if (result.RequirementsSkipped > 0) msg += $", {result.RequirementsSkipped} skipped (already exist)";
            TempData["Success"] = msg + ".";
        }
        else
        {
            TempData["Error"] = $"Import failed: {result.ErrorMessage}";
        }

        return RedirectToAction(nameof(Import));
    }

    [HttpGet]
    public async Task<IActionResult> Requirements(int page = 1, string? search = null, int? chapterId = null)
    {
        const int pageSize = 25;
        var query = context.AsvsRequirements
            .Include(r => r.Chapter)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(r => r.RequirementId.Contains(search) || r.Description.Contains(search));

        if (chapterId.HasValue)
            query = query.Where(r => r.ChapterId == chapterId.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(r => r.Chapter.DisplayOrder)
            .ThenBy(r => r.DisplayOrder)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Chapters = await context.AsvsChapters.OrderBy(c => c.DisplayOrder).ToListAsync();
        ViewBag.Search = search;
        ViewBag.SelectedChapterId = chapterId;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling((double)total / pageSize);
        ViewBag.TotalCount = total;

        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleRequirement(int id)
    {
        var req = await context.AsvsRequirements.FindAsync(id);
        if (req is null) return NotFound();
        req.IsActive = !req.IsActive;
        await context.SaveChangesAsync();
        return Ok(new { isActive = req.IsActive });
    }

    [HttpGet]
    public async Task<IActionResult> Users(int page = 1)
    {
        const int pageSize = 20;
        var users = await context.Users
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var total = await context.Users.CountAsync();
        var usersWithRoles = new List<UserProfileWithRoles>();

        foreach (var u in users)
        {
            var roles = await userManager.GetRolesAsync(u);
            usersWithRoles.Add(new UserProfileWithRoles
            {
                Id = u.Id,
                Email = u.Email!,
                FullName = u.FullName,
                Organization = u.Organization,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                Roles = roles
            });
        }

        var vm = new UserManagementViewModel
        {
            Users = usersWithRoles,
            CurrentPage = page,
            TotalPages = (int)Math.Ceiling((double)total / pageSize),
            TotalCount = total
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserStatus(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        user.IsActive = !user.IsActive;
        await userManager.UpdateAsync(user);
        return Ok(new { isActive = user.IsActive });
    }

    [HttpGet]
    public async Task<IActionResult> AuditLogs(int page = 1)
    {
        var (items, total) = await auditService.GetPagedLogsAsync(page, 30);
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling((double)total / 30);
        ViewBag.TotalCount = total;
        return View(items.ToList());
    }
}
