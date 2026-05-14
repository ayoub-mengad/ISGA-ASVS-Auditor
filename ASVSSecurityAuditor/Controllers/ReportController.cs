using ASVSSecurityAuditor.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASVSSecurityAuditor.Controllers;

[Authorize]
public class ReportController(IPdfExportService pdfService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> ExportAssessmentPdf(int assessmentId)
    {
        var pdfBytes = await pdfService.ExportAssessmentReportAsync(assessmentId);
        return File(pdfBytes, "application/pdf", $"assessment-{assessmentId}-report.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> ExportExecutiveSummaryPdf(int assessmentId)
    {
        var pdfBytes = await pdfService.ExportExecutiveSummaryAsync(assessmentId);
        return File(pdfBytes, "application/pdf", $"assessment-{assessmentId}-executive-summary.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> ExportChecklistPdf()
    {
        var pdfBytes = await pdfService.ExportChecklistAsync();
        return File(pdfBytes, "application/pdf", "asvs-checklist.pdf");
    }
}
