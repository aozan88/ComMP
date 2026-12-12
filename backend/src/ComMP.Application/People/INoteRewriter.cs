namespace ComMP.Application.People;

/// <summary>
/// Optional AI provider seam (ROADMAP Milestone 2). It may only rephrase the deterministic draft
/// built from staff-selected facts; it receives no profile data and its output is always shown to
/// staff for confirmation. No provider ships in Demo-1, so <see cref="NoNoteRewriter"/> is used.
/// </summary>
public interface INoteRewriter
{
    /// <summary>Returns a rephrased note, or null to keep the draft.</summary>
    Task<string?> RewriteAsync(FollowUpSelections selections, string draft, string language, CancellationToken ct);
}

public sealed class NoNoteRewriter : INoteRewriter
{
    public Task<string?> RewriteAsync(FollowUpSelections selections, string draft, string language, CancellationToken ct) =>
        Task.FromResult<string?>(null);
}
