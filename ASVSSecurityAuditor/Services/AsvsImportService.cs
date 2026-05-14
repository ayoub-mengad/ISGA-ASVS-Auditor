using ASVSSecurityAuditor.Data;
using ASVSSecurityAuditor.Models.DTOs;
using ASVSSecurityAuditor.Models.Entities;
using ASVSSecurityAuditor.Repositories.Interfaces;
using ASVSSecurityAuditor.Services.Interfaces;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ASVSSecurityAuditor.Services;

public class AsvsImportService(
    IAsvsRepository asvsRepo,
    ApplicationDbContext context,
    IAuditService auditService,
    ILogger<AsvsImportService> logger) : IAsvsImportService
{
    // Maps XLSX sheet names → (chapterNumber, chapterName)
    private static readonly Dictionary<string, (string Num, string DisplayName)> SheetChapterMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Architecture"]        = ("V1",  "Architecture, Design and Threat Modeling"),
        ["Authentication"]      = ("V2",  "Authentication"),
        ["Session Management"]  = ("V3",  "Session Management"),
        ["Access Control"]      = ("V4",  "Access Control"),
        ["Validation"]          = ("V5",  "Validation, Sanitization and Encoding"),
        ["Cryptography"]        = ("V6",  "Stored Cryptography"),
        ["Error Handling"]      = ("V7",  "Error Handling and Logging"),
        ["Data Protection"]     = ("V8",  "Data Protection"),
        ["Communications"]      = ("V9",  "Communication"),
        ["Malicious Code"]      = ("V10", "Malicious Code"),
        ["Business Logic"]      = ("V11", "Business Logic"),
        ["Files and Resources"] = ("V12", "Files and Resources"),
        ["API"]                 = ("V13", "API and Web Service"),
        ["Configuration"]       = ("V14", "Configuration"),
    };

    // ---------------------------------------------------------------
    // File-path entry point (auto-detects format)
    // ---------------------------------------------------------------
    public async Task<ImportResultDto> ImportFromFilePathAsync(string filePath, string userId)
    {
        using var stream = File.OpenRead(filePath);
        var ext = Path.GetExtension(filePath);
        return ext.Equals(".xlsx", StringComparison.OrdinalIgnoreCase)
            ? await ImportFromXlsxAsync(stream, Path.GetFileName(filePath), userId)
            : await ImportFromCsvAsync(stream, Path.GetFileName(filePath), userId);
    }

    // ---------------------------------------------------------------
    // XLSX import
    // ---------------------------------------------------------------
    public async Task<ImportResultDto> ImportFromXlsxAsync(Stream xlsxStream, string fileName, string userId)
    {
        var result = new ImportResultDto();
        var importFile = await CreateImportFileRecord(fileName, userId);
        result.ImportedFileId = importFile.Id;

        try
        {
            var flatRecords = ParseXlsx(xlsxStream);
            result = await PersistRecords(flatRecords, fileName, userId, importFile, result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error importing XLSX file {FileName}", fileName);
            importFile.Status = ImportStatus.Failed;
            importFile.ErrorMessage = ex.Message;
            result.ErrorMessage = ex.Message;
        }

        context.ImportedFiles.Update(importFile);
        await context.SaveChangesAsync();
        return result;
    }

    // ---------------------------------------------------------------
    // CSV import (unchanged logic, refactored to share PersistRecords)
    // ---------------------------------------------------------------
    public async Task<ImportResultDto> ImportFromCsvAsync(Stream csvStream, string fileName, string userId)
    {
        var result = new ImportResultDto();
        var importFile = await CreateImportFileRecord(fileName, userId);
        result.ImportedFileId = importFile.Id;

        try
        {
            var flatRecords = ReadCsvRecords(csvStream);
            result = await PersistRecords(flatRecords, fileName, userId, importFile, result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error importing CSV file {FileName}", fileName);
            importFile.Status = ImportStatus.Failed;
            importFile.ErrorMessage = ex.Message;
            result.ErrorMessage = ex.Message;
        }

        context.ImportedFiles.Update(importFile);
        await context.SaveChangesAsync();
        return result;
    }

    // ---------------------------------------------------------------
    // Shared persistence logic
    // ---------------------------------------------------------------
    private async Task<ImportResultDto> PersistRecords(
        List<AsvsCsvRecord> records,
        string fileName,
        string userId,
        ImportedFile importFile,
        ImportResultDto result)
    {
        var chapterMap = await asvsRepo.GetChapterIdMapAsync();
        var newChapters = new Dictionary<string, AsvsChapter>();

        // Pass 1 — collect new chapters
        foreach (var record in records)
        {
            if (string.IsNullOrWhiteSpace(record.RequirementNumber)) continue;
            var chapterNum = record.ChapterNumber?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(chapterNum)
                && !chapterMap.ContainsKey(chapterNum)
                && !newChapters.ContainsKey(chapterNum))
            {
                newChapters[chapterNum] = new AsvsChapter
                {
                    ChapterNumber = chapterNum,
                    Name = record.ChapterName?.Trim() ?? chapterNum,
                    DisplayOrder = newChapters.Count + chapterMap.Count + 1
                };
            }
        }

        if (newChapters.Any())
        {
            await asvsRepo.BulkInsertChaptersAsync(newChapters.Values);
            result.ChaptersImported = newChapters.Count;
            chapterMap = await asvsRepo.GetChapterIdMapAsync();
        }

        // Pass 2 — insert requirements
        var requirements = new List<AsvsRequirement>();
        int orderIndex = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .CountAsync(context.AsvsRequirements) + 1;

        foreach (var record in records)
        {
            if (string.IsNullOrWhiteSpace(record.RequirementNumber)) continue;

            var reqId = record.RequirementNumber.Trim();
            if (await asvsRepo.RequirementExistsAsync(reqId))
            {
                result.RequirementsSkipped++;
                continue;
            }

            var chapterNum = record.ChapterNumber?.Trim() ?? string.Empty;
            if (!chapterMap.TryGetValue(chapterNum, out var chapterId))
            {
                result.RecordsFailed++;
                result.Warnings.Add($"Chapter '{chapterNum}' not found for requirement '{reqId}'");
                continue;
            }

            int level = 1;
            if (!string.IsNullOrEmpty(record.L3) && record.L3 != "✓") level = 3;
            else if (!string.IsNullOrEmpty(record.L2) && record.L2 != "✓") level = 2;

            requirements.Add(new AsvsRequirement
            {
                RequirementId = reqId,
                Section = record.SectionNumber?.Trim() ?? string.Empty,
                Name = record.SectionName?.Trim() ?? reqId,
                Description = record.RequirementText?.Trim() ?? string.Empty,
                L1 = record.L1,
                L2 = record.L2,
                L3 = record.L3,
                CweId = record.Cwe,
                NistId = record.Nist,
                AsvsLevel = level,
                ChapterId = chapterId,
                DisplayOrder = orderIndex++
            });
        }

        if (requirements.Any())
        {
            await asvsRepo.BulkInsertRequirementsAsync(requirements);
            result.RequirementsImported = requirements.Count;
        }

        importFile.Status = ImportStatus.Completed;
        importFile.RecordsImported = result.RequirementsImported;
        importFile.RecordsFailed = result.RecordsFailed;
        importFile.CompletedAt = DateTime.UtcNow;
        result.Success = true;

        await auditService.LogAsync(AuditAction.Import, nameof(ImportedFile), importFile.Id,
            $"Imported {result.RequirementsImported} requirements from {fileName}", userId);

        return result;
    }

    // ---------------------------------------------------------------
    // XLSX → flat AsvsCsvRecord list
    // ---------------------------------------------------------------
    private List<AsvsCsvRecord> ParseXlsx(Stream stream)
    {
        var result = new List<AsvsCsvRecord>();

        using var wb = new XLWorkbook(stream);

        int sheetOrder = 0;
        foreach (var ws in wb.Worksheets)
        {
            if (!SheetChapterMap.TryGetValue(ws.Name.Trim(), out var chapterInfo))
            {
                logger.LogDebug("Skipping sheet '{Sheet}' — not a recognized ASVS chapter", ws.Name);
                continue;
            }

            sheetOrder++;
            var (chapterNum, chapterDisplayName) = chapterInfo;
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            string currentSection = string.Empty;
            string currentSectionName = string.Empty;

            // Row 1 is header — start from row 2
            for (int r = 2; r <= lastRow; r++)
            {
                var itemCell  = ws.Cell(r, 1).GetString().Trim();
                var cweCell   = ws.Cell(r, 2).GetString().Trim().Replace("CWE-", "").Trim();
                var levelCell = ws.Cell(r, 3).GetString().Trim();
                var descCell  = ws.Cell(r, 4).GetString().Trim();

                // Section header row: C1 empty, C4 starts with "V"
                if (string.IsNullOrEmpty(itemCell) && descCell.StartsWith("V", StringComparison.Ordinal))
                {
                    // e.g. "V2.1 Password Security Requirements"
                    var spaceIdx = descCell.IndexOf(' ');
                    currentSection = spaceIdx > 0 ? descCell[..spaceIdx] : descCell;
                    currentSectionName = spaceIdx > 0 ? descCell[(spaceIdx + 1)..] : descCell;
                    continue;
                }

                // Skip blank or non-requirement rows
                if (string.IsNullOrEmpty(itemCell)) continue;
                if (!char.IsDigit(itemCell[0])) continue;

                // Clean markdown links from description: ([text](url)) → ""
                var cleanDesc = Regex.Replace(descCell, @"\s*\(\[.*?\]\(.*?\)\)", "").Trim();

                if (!int.TryParse(levelCell, out var level)) level = 1;

                result.Add(new AsvsCsvRecord
                {
                    ChapterNumber   = chapterNum,
                    ChapterName     = chapterDisplayName,
                    SectionNumber   = currentSection,
                    SectionName     = currentSectionName,
                    RequirementNumber = itemCell,
                    RequirementText = cleanDesc,
                    L1 = level >= 1 ? "✓" : null,
                    L2 = level >= 2 ? "✓" : null,
                    L3 = level >= 3 ? "✓" : null,
                    Cwe = string.IsNullOrEmpty(cweCell) ? null : cweCell,
                    Nist = null
                });
            }
        }

        logger.LogInformation("Parsed {Count} requirements from XLSX across {Sheets} sheets",
            result.Count, sheetOrder);

        return result;
    }

    // ---------------------------------------------------------------
    // CSV reader
    // ---------------------------------------------------------------
    private static List<AsvsCsvRecord> ReadCsvRecords(Stream stream)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated = null,
            MissingFieldFound = null,
            BadDataFound = null
        };
        using var csv = new CsvReader(reader, config);
        return csv.GetRecords<AsvsCsvRecord>().ToList();
    }

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------
    private async Task<ImportedFile> CreateImportFileRecord(string fileName, string userId)
    {
        var f = new ImportedFile
        {
            OriginalFileName = fileName,
            StoredFileName = fileName,
            Status = ImportStatus.Processing,
            ImportedByUserId = userId
        };
        await context.ImportedFiles.AddAsync(f);
        await context.SaveChangesAsync();
        return f;
    }
}
