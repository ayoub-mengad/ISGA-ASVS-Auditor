using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace ASVSSecurityAuditor.Models.Entities;

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)]
    public string? FirstName { get; set; }

    [MaxLength(100)]
    public string? LastName { get; set; }

    [MaxLength(200)]
    public string? Organization { get; set; }

    [MaxLength(100)]
    public string? JobTitle { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginAt { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public ICollection<Assessment> Assessments { get; set; } = new List<Assessment>();

    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
