using ASVSSecurityAuditor.Models.DTOs;

namespace ASVSSecurityAuditor.Services.Interfaces;

public interface IPdfExportService
{
    Task<byte[]> ExportAssessmentReportAsync(int assessmentId);
    Task<byte[]> ExportExecutiveSummaryAsync(int assessmentId);
    Task<byte[]> ExportChecklistAsync();
}
