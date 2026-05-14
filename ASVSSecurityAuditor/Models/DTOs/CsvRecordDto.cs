using CsvHelper.Configuration.Attributes;

namespace ASVSSecurityAuditor.Models.DTOs;

public class AsvsCsvRecord
{
    [Name("Chapter #")]
    public string? ChapterNumber { get; set; }

    [Name("Chapter Name")]
    public string? ChapterName { get; set; }

    [Name("Section #")]
    public string? SectionNumber { get; set; }

    [Name("Section Name")]
    public string? SectionName { get; set; }

    [Name("Req #")]
    public string? RequirementNumber { get; set; }

    [Name("Requirement")]
    public string? RequirementText { get; set; }

    [Name("L1")]
    public string? L1 { get; set; }

    [Name("L2")]
    public string? L2 { get; set; }

    [Name("L3")]
    public string? L3 { get; set; }

    [Name("CWE")]
    public string? Cwe { get; set; }

    [Name("NIST")]
    public string? Nist { get; set; }
}
