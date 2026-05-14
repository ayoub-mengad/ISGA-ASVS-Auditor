using ASVSSecurityAuditor.Models.Entities;

namespace ASVSSecurityAuditor.Models.ViewModels;

public class ChecklistViewModel
{
    public List<AsvsChapter> Chapters { get; set; } = [];
    public string? SearchTerm { get; set; }
    public int? SelectedChapterId { get; set; }
    public int? SelectedLevel { get; set; }
    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public List<AsvsRequirement> Requirements { get; set; } = [];
}

public class RequirementDetailViewModel
{
    public AsvsRequirement Requirement { get; set; } = null!;
    public string? AiExplanation { get; set; }
}
