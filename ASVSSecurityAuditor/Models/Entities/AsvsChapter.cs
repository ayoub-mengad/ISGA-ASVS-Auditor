using System.ComponentModel.DataAnnotations;

namespace ASVSSecurityAuditor.Models.Entities;

public class AsvsChapter
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string ChapterNumber { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<AsvsRequirement> Requirements { get; set; } = new List<AsvsRequirement>();
}
