namespace ASVSSecurityAuditor.Models.DTOs;

public class ImportResultDto
{
    public bool Success { get; set; }
    public int ChaptersImported { get; set; }
    public int RequirementsImported { get; set; }
    public int RequirementsSkipped { get; set; }
    public int RecordsFailed { get; set; }
    public string? ErrorMessage { get; set; }
    public List<string> Warnings { get; set; } = [];
    public int ImportedFileId { get; set; }
}
