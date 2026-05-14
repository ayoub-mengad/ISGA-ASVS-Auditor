using ASVSSecurityAuditor.Data;
using ASVSSecurityAuditor.Models.DTOs;
using ASVSSecurityAuditor.Repositories.Interfaces;
using ASVSSecurityAuditor.Services.Interfaces;
using iText.IO.Font.Constants;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Borders;
using iText.Layout.Element;
using iText.Layout.Properties;
using Microsoft.EntityFrameworkCore;

namespace ASVSSecurityAuditor.Services;

public class PdfExportService(
    IAssessmentService assessmentService,
    ApplicationDbContext context) : IPdfExportService
{
    private static readonly Color IBM_BLUE = new DeviceRgb(15, 98, 254);
    private static readonly Color DARK_BG = new DeviceRgb(22, 22, 22);
    private static readonly Color SUCCESS = new DeviceRgb(36, 161, 72);
    private static readonly Color DANGER = new DeviceRgb(218, 30, 40);
    private static readonly Color WARNING = new DeviceRgb(241, 194, 27);
    private static readonly Color NEUTRAL = new DeviceRgb(141, 141, 141);

    public async Task<byte[]> ExportAssessmentReportAsync(int assessmentId)
    {
        var report = await assessmentService.GenerateReportAsync(assessmentId);
        var detail = await assessmentService.GetAssessmentDetailAsync(assessmentId);
        if (detail is null) throw new InvalidOperationException("Assessment not found");

        using var ms = new MemoryStream();
        using var writer = new PdfWriter(ms);
        using var pdf = new PdfDocument(writer);
        using var doc = new Document(pdf, PageSize.A4);
        doc.SetMargins(36, 36, 36, 36);

        var boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
        var regularFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

        AddHeader(doc, boldFont, "ASVS Security Assessment Report", report.AssessmentName);
        AddExecutiveSummary(doc, boldFont, regularFont, report);
        AddChapterBreakdown(doc, boldFont, regularFont, report);
        AddDetailedResults(doc, boldFont, regularFont, detail);
        AddFooter(doc, regularFont);

        doc.Close();
        return ms.ToArray();
    }

    public async Task<byte[]> ExportExecutiveSummaryAsync(int assessmentId)
    {
        var report = await assessmentService.GenerateReportAsync(assessmentId);

        using var ms = new MemoryStream();
        using var writer = new PdfWriter(ms);
        using var pdf = new PdfDocument(writer);
        using var doc = new Document(pdf, PageSize.A4);
        doc.SetMargins(50, 50, 50, 50);

        var boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
        var regularFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

        AddHeader(doc, boldFont, "Executive Security Summary", report.AssessmentName);
        AddExecutiveSummary(doc, boldFont, regularFont, report);
        AddRecommendations(doc, boldFont, regularFont, report);
        AddFooter(doc, regularFont);

        doc.Close();
        return ms.ToArray();
    }

    public async Task<byte[]> ExportChecklistAsync()
    {
        var chapters = await context.AsvsChapters
            .Include(c => c.Requirements.Where(r => r.IsActive))
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();

        using var ms = new MemoryStream();
        using var writer = new PdfWriter(ms);
        using var pdf = new PdfDocument(writer);
        using var doc = new Document(pdf, PageSize.A4.Rotate());
        doc.SetMargins(30, 30, 30, 30);

        var boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
        var regularFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

        doc.Add(new Paragraph("OWASP ASVS Checklist")
            .SetFont(boldFont).SetFontSize(20).SetFontColor(IBM_BLUE).SetMarginBottom(20));

        foreach (var chapter in chapters)
        {
            doc.Add(new Paragraph($"{chapter.ChapterNumber}: {chapter.Name}")
                .SetFont(boldFont).SetFontSize(12).SetFontColor(IBM_BLUE).SetMarginTop(15).SetMarginBottom(5));

            var table = new Table(new float[] { 1.5f, 5f, 1f, 1f, 1f, 1.5f })
                .SetWidth(UnitValue.CreatePercentValue(100));

            AddTableHeader(table, boldFont, "Req ID", "Requirement", "L1", "L2", "L3", "CWE");

            foreach (var req in chapter.Requirements.OrderBy(r => r.DisplayOrder))
            {
                table.AddCell(CreateCell(req.RequirementId, regularFont, 7));
                table.AddCell(CreateCell(req.Description.Length > 150 ? req.Description[..150] + "…" : req.Description, regularFont, 7));
                table.AddCell(CreateCenteredCell(string.IsNullOrEmpty(req.L1) ? "" : "✓", regularFont, 7));
                table.AddCell(CreateCenteredCell(string.IsNullOrEmpty(req.L2) ? "" : "✓", regularFont, 7));
                table.AddCell(CreateCenteredCell(string.IsNullOrEmpty(req.L3) ? "" : "✓", regularFont, 7));
                table.AddCell(CreateCell(req.CweId ?? "", regularFont, 7));
            }
            doc.Add(table);
        }

        doc.Close();
        return ms.ToArray();
    }

    private static void AddHeader(Document doc, PdfFont bold, string title, string subtitle)
    {
        doc.Add(new Paragraph("ASVS Security Auditor")
            .SetFont(bold).SetFontSize(10).SetFontColor(NEUTRAL));
        doc.Add(new Paragraph(title)
            .SetFont(bold).SetFontSize(22).SetFontColor(IBM_BLUE).SetMarginBottom(4));
        doc.Add(new Paragraph(subtitle)
            .SetFont(bold).SetFontSize(13).SetMarginBottom(8));
        doc.Add(new Paragraph($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC")
            .SetFontSize(9).SetFontColor(NEUTRAL).SetMarginBottom(20));
        doc.Add(new LineSeparator(new iText.Kernel.Pdf.Canvas.Draw.SolidLine()).SetMarginBottom(16));
    }

    private static void AddExecutiveSummary(Document doc, PdfFont bold, PdfFont regular, ComplianceReportDto report)
    {
        doc.Add(new Paragraph("Executive Summary").SetFont(bold).SetFontSize(14).SetMarginBottom(10));

        var scoreColor = report.SecurityScore >= 80 ? SUCCESS : report.SecurityScore >= 60 ? WARNING : DANGER;
        doc.Add(new Paragraph($"Security Score: {report.SecurityScore}/100  |  Maturity Level: {report.MaturityLevel}  |  Risk: {report.RiskRating}")
            .SetFont(bold).SetFontSize(12).SetFontColor(scoreColor).SetMarginBottom(12));

        var table = new Table(new float[] { 1, 1, 1, 1, 1 }).SetWidth(UnitValue.CreatePercentValue(100));
        AddTableHeader(table, bold, "Total", "Valid", "Not Valid", "N/A", "Pending");
        table.AddCell(CreateCenteredCell(report.TotalRequirements.ToString(), regular));
        table.AddCell(CreateColorCell(report.ValidCount.ToString(), regular, SUCCESS));
        table.AddCell(CreateColorCell(report.NotValidCount.ToString(), regular, DANGER));
        table.AddCell(CreateColorCell(report.NotApplicableCount.ToString(), regular, NEUTRAL));
        table.AddCell(CreateColorCell(report.PendingCount.ToString(), regular, WARNING));
        doc.Add(table.SetMarginBottom(20));

        doc.Add(new Paragraph($"Overall Compliance Rate: {report.OverallComplianceRate:F1}%")
            .SetFont(bold).SetFontSize(11).SetMarginBottom(16));
    }

    private static void AddChapterBreakdown(Document doc, PdfFont bold, PdfFont regular, ComplianceReportDto report)
    {
        doc.Add(new Paragraph("Chapter-by-Chapter Analysis").SetFont(bold).SetFontSize(14).SetMarginTop(10).SetMarginBottom(10));

        var table = new Table(new float[] { 1.5f, 4f, 1f, 1f, 1f, 1.5f })
            .SetWidth(UnitValue.CreatePercentValue(100));
        AddTableHeader(table, bold, "Chapter", "Name", "Valid", "Failed", "Compliance", "Risk");

        foreach (var c in report.ChapterReports)
        {
            table.AddCell(CreateCell(c.ChapterNumber, regular));
            table.AddCell(CreateCell(c.ChapterName, regular));
            table.AddCell(CreateCenteredCell(c.ValidCount.ToString(), regular));
            table.AddCell(CreateCenteredCell(c.NotValidCount.ToString(), regular));
            table.AddCell(CreateCenteredCell($"{c.ComplianceRate:F0}%", regular));
            var riskColor = c.RiskLevel == "Low" ? SUCCESS : c.RiskLevel == "Medium" ? WARNING : DANGER;
            table.AddCell(CreateColorCell(c.RiskLevel, regular, riskColor));
        }
        doc.Add(table.SetMarginBottom(20));
    }

    private static void AddDetailedResults(Document doc, PdfFont bold, PdfFont regular, AssessmentDetailDto detail)
    {
        doc.Add(new AreaBreak(AreaBreakType.NEXT_PAGE));
        doc.Add(new Paragraph("Detailed Assessment Results").SetFont(bold).SetFontSize(14).SetMarginBottom(10));

        foreach (var chapter in detail.ChapterResults)
        {
            doc.Add(new Paragraph($"{chapter.ChapterNumber}: {chapter.ChapterName}")
                .SetFont(bold).SetFontSize(11).SetFontColor(IBM_BLUE).SetMarginTop(12).SetMarginBottom(5));

            var table = new Table(new float[] { 1.5f, 4f, 1.5f, 3f })
                .SetWidth(UnitValue.CreatePercentValue(100));
            AddTableHeader(table, bold, "Req ID", "Description", "Status", "Notes");

            foreach (var req in chapter.Requirements)
            {
                table.AddCell(CreateCell(req.RequirementCode, regular, 8));
                table.AddCell(CreateCell(req.Description.Length > 100 ? req.Description[..100] + "…" : req.Description, regular, 8));
                var statusColor = req.Status switch
                {
                    Models.Entities.ComplianceStatus.Valid => SUCCESS,
                    Models.Entities.ComplianceStatus.NotValid => DANGER,
                    Models.Entities.ComplianceStatus.NotApplicable => NEUTRAL,
                    _ => WARNING
                };
                table.AddCell(CreateColorCell(req.Status.ToString(), regular, statusColor, 8));
                table.AddCell(CreateCell(req.Notes ?? "", regular, 8));
            }
            doc.Add(table);
        }
    }

    private static void AddRecommendations(Document doc, PdfFont bold, PdfFont regular, ComplianceReportDto report)
    {
        if (!report.Recommendations.Any()) return;
        doc.Add(new Paragraph("Recommendations").SetFont(bold).SetFontSize(14).SetMarginTop(16).SetMarginBottom(8));
        foreach (var rec in report.Recommendations)
            doc.Add(new Paragraph($"• {rec}").SetFont(regular).SetFontSize(10).SetMarginBottom(4));
    }

    private static void AddFooter(Document doc, PdfFont regular)
    {
        doc.Add(new LineSeparator(new iText.Kernel.Pdf.Canvas.Draw.SolidLine()).SetMarginTop(20));
        doc.Add(new Paragraph("Generated by ASVS Security Auditor | Powered by OWASP ASVS")
            .SetFont(regular).SetFontSize(8).SetFontColor(NEUTRAL).SetTextAlignment(TextAlignment.CENTER));
    }

    private static void AddTableHeader(Table table, PdfFont bold, params string[] headers)
    {
        foreach (var h in headers)
            table.AddHeaderCell(new Cell().Add(new Paragraph(h).SetFont(bold).SetFontSize(9))
                .SetBackgroundColor(new DeviceRgb(39, 39, 39)).SetFontColor(ColorConstants.WHITE));
    }

    private static Cell CreateCell(string text, PdfFont font, float size = 9) =>
        new Cell().Add(new Paragraph(text).SetFont(font).SetFontSize(size)).SetPadding(4);

    private static Cell CreateCenteredCell(string text, PdfFont font, float size = 9) =>
        new Cell().Add(new Paragraph(text).SetFont(font).SetFontSize(size).SetTextAlignment(TextAlignment.CENTER)).SetPadding(4);

    private static Cell CreateColorCell(string text, PdfFont font, Color color, float size = 9) =>
        new Cell().Add(new Paragraph(text).SetFont(font).SetFontSize(size).SetFontColor(color)
            .SetTextAlignment(TextAlignment.CENTER)).SetPadding(4);
}
