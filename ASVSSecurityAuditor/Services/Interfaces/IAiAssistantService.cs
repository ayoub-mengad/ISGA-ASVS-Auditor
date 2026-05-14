namespace ASVSSecurityAuditor.Services.Interfaces;

public interface IAiAssistantService
{
    Task<string> ExplainRequirementAsync(string requirementId, string description);
    Task<string> GetRemediationGuidanceAsync(string requirementId, string description, string? context = null);
    Task<string> AskQuestionAsync(string question, string? contextRequirementId = null);
}
