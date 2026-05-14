using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ASVSSecurityAuditor.Models.Entities;

public enum ImportStatus
{
    Pending,
    Processing,
    Completed,
    Failed
}

public class ImportedFile
{
    public int Id { get; set; }

    [Required, MaxLength(300)]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string StoredFileName { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public ImportStatus Status { get; set; } = ImportStatus.Pending;

    public int RecordsImported { get; set; }

    public int RecordsFailed { get; set; }

    [MaxLength(2000)]
    public string? ErrorMessage { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public string ImportedByUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(ImportedByUserId))]
    public ApplicationUser? ImportedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }
}
