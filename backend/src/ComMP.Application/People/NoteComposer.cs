using System.Globalization;
using System.Text;

namespace ComMP.Application.People;

public sealed record FollowUpSelections(
    DateOnly ContactedOn,
    string? Engagement,
    string? ParticipationTendency,
    string? DevelopmentStage,
    string? Action,
    IReadOnlyList<string> Observations,
    DateOnly? NextFollowUpOn);

/// <summary>
/// Builds the suggested note from staff selections only (PEOPLE-04). Deterministic: the same
/// selections always give the same text, and nothing is inferred beyond what was selected.
/// </summary>
public static class NoteComposer
{
    public static string Compose(FollowUpSelections s, FollowUpOptions options, string language)
    {
        ArgumentNullException.ThrowIfNull(s);
        ArgumentNullException.ThrowIfNull(options);
        var de = language == "de";
        // Same day.month.year form in both languages; fixed so the note never depends on ICU data.
        static string D(DateOnly d) => d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        string L(List<FollowUpChoice> list, string? key) => list.Find(c => c.Key == key)?.Label(language) ?? key ?? string.Empty;

        var sb = new StringBuilder();
        sb.Append(de
            ? $"Kontakt am {D(s.ContactedOn)}."
            : $"{D(s.ContactedOn)} tarihinde görüşüldü.");

        if (s.Observations.Count > 0)
        {
            var items = string.Join(", ", s.Observations.Select(o => L(options.Observations, o)));
            sb.Append(de ? $" Beobachtet: {items}." : $" Gözlem: {items}.");
        }

        if (s.Engagement is not null)
        {
            sb.Append(de ? $" Beteiligung: {L(options.Engagement, s.Engagement)}." : $" Katılım durumu: {L(options.Engagement, s.Engagement)}.");
        }

        if (s.ParticipationTendency is not null)
        {
            sb.Append(de
                ? $" Teilnahmeneigung: {L(options.ParticipationTendency, s.ParticipationTendency)}."
                : $" Katılım eğilimi: {L(options.ParticipationTendency, s.ParticipationTendency)}.");
        }

        if (s.DevelopmentStage is not null)
        {
            sb.Append(de
                ? $" Entwicklungsstufe: {L(options.DevelopmentStage, s.DevelopmentStage)}."
                : $" Gelişim aşaması: {L(options.DevelopmentStage, s.DevelopmentStage)}.");
        }

        if (s.Action is not null)
        {
            sb.Append(de ? $" Nächster Schritt: {L(options.Action, s.Action)}" : $" Sonraki adım: {L(options.Action, s.Action)}");
            sb.Append(s.NextFollowUpOn is { } next
                ? (de ? $" bis {D(next)}." : $" ({D(next)} tarihine kadar).")
                : ".");
        }
        else if (s.NextFollowUpOn is { } next)
        {
            sb.Append(de ? $" Nächste Nachverfolgung: {D(next)}." : $" Sonraki takip: {D(next)}.");
        }

        return sb.ToString();
    }
}
