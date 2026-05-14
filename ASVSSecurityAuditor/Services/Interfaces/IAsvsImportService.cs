using ASVSSecurityAuditor.Models.DTOs;

namespace ASVSSecurityAuditor.Services.Interfaces;

public interface IAsvsImportService
{
    Task<ImportResultDto> ImportFromCsvAsync(Stream csvStream, string fileName, string userId);
    Task<ImportResultDto> ImportFromXlsxAsync(Stream xlsxStream, string fileName, string userId);
    Task<ImportResultDto> ImportFromFilePathAsync(string filePath, string userId);
}
