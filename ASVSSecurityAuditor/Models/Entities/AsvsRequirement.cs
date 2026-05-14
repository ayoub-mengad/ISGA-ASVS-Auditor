using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ASVSSecurityAuditor.Models.Entities;

public class AsvsRequirement
{
    public int Id { get; set; }

    [Required, MaxLength(30)]
    public string RequirementId { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Section { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? L1 { get; set; }

    [MaxLength(50)]
    public string? L2 { get; set; }

    [MaxLength(50)]
    public string? L3 { get; set; }

    [MaxLength(50)]
    public string? CweId { get; set; }

    [MaxLength(50)]
    public string? NistId { get; set; }

    [MaxLength(500)]
    public string? ReferenceUrl { get; set; }

    public int AsvsLevel { get; set; } = 1;

    public bool IsActive { get; set; } = true;

    public int DisplayOrder { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public int ChapterId { get; set; }

    [ForeignKey(nameof(ChapterId))]
    public AsvsChapter Chapter { get; set; } = null!;

    public ICollection<AssessmentResult> AssessmentResults { get; set; } = new List<AssessmentResult>();
}
