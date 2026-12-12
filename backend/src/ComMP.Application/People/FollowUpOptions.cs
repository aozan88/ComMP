namespace ComMP.Application.People;

/// <summary>A selectable follow-up value with its label per language.</summary>
public sealed class FollowUpChoice
{
    public string Key { get; set; } = string.Empty;

    public Dictionary<string, string> Labels { get; set; } = [];

    public string Label(string language) =>
        Labels.TryGetValue(language, out var l) ? l : Labels.Values.FirstOrDefault() ?? Key;
}

/// <summary>
/// Organization-configurable follow-up choices (PEOPLE-03, PEOPLE-06), from the product's
/// "FollowUp" configuration section. Labels are transparent and non-diagnostic.
/// </summary>
public sealed class FollowUpOptions
{
    public const string SectionName = "FollowUp";

    public List<FollowUpChoice> Engagement { get; set; } = [];
    public List<FollowUpChoice> ParticipationTendency { get; set; } = [];
    public List<FollowUpChoice> DevelopmentStage { get; set; } = [];
    public List<FollowUpChoice> Action { get; set; } = [];
    public List<FollowUpChoice> Observations { get; set; } = [];

    /// <summary>Purposes for which optional consent can be recorded (D-24).</summary>
    public List<FollowUpChoice> ConsentPurposes { get; set; } = [];

    public string PrivacyNoticeVersion { get; set; } = "2026-12";
}
