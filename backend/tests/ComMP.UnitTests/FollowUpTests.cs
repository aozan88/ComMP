using ComMP.Application.People;
using ComMP.Domain.Common;
using ComMP.Domain.People;

namespace ComMP.UnitTests;

public sealed class FollowUpTests
{
    private static readonly FollowUpOptions Options = new()
    {
        Engagement = [new FollowUpChoice { Key = "regular", Labels = new() { ["tr"] = "Düzenli", ["de"] = "Regelmäßig" } }],
        Action = [new FollowUpChoice { Key = "call", Labels = new() { ["tr"] = "Telefonla ara", ["de"] = "Anrufen" } }],
        Observations = [new FollowUpChoice { Key = "asked_questions", Labels = new() { ["tr"] = "Soru sordu", ["de"] = "Hat Fragen gestellt" } }],
    };

    private static readonly FollowUpSelections Selections =
        new(new DateOnly(2026, 12, 1), "regular", null, null, "call", ["asked_questions"], new DateOnly(2026, 12, 8));

    [Fact]
    public void Note_is_deterministic_and_uses_only_the_selected_facts()
    {
        var first = NoteComposer.Compose(Selections, Options, "tr");
        var second = NoteComposer.Compose(Selections, Options, "tr");

        Assert.Equal(first, second);
        Assert.Equal("01.12.2026 tarihinde görüşüldü. Gözlem: Soru sordu. Katılım durumu: Düzenli. Sonraki adım: Telefonla ara (08.12.2026 tarihine kadar).", first);
        Assert.DoesNotContain("eğilim", first, StringComparison.Ordinal);
    }

    [Fact]
    public void Note_follows_the_requested_language()
    {
        var note = NoteComposer.Compose(Selections, Options, "de");
        Assert.StartsWith("Kontakt am 01.12.2026.", note, StringComparison.Ordinal);
        Assert.Contains("Anrufen bis 08.12.2026.", note, StringComparison.Ordinal);
    }

    [Fact]
    public void Follow_up_needs_a_summary_and_a_next_date_after_the_contact()
    {
        var personId = Guid.CreateVersion7();
        var day = new DateOnly(2026, 12, 1);
        FollowUp Create(string summary, DateOnly? next) => new(Guid.Empty, personId, Guid.CreateVersion7(), null, DateTimeOffset.UtcNow, day,
            null, null, null, null, [], next, summary, null);

        Assert.Throws<DomainException>(() => Create(" ", null));
        Assert.Throws<DomainException>(() => Create("Not", day.AddDays(-1)));
        Assert.False(Create("Not", day).HasPrivateNote);
    }

    [Fact]
    public void Applying_a_follow_up_updates_the_card_but_keeps_unselected_values()
    {
        var person = new Person(Guid.CreateVersion7(), "Test", "Kişi", "tr", DateTimeOffset.UtcNow);
        var day = new DateOnly(2026, 12, 1);
        person.ApplyFollowUp(new FollowUp(Guid.Empty, person.Id, Guid.CreateVersion7(), null, DateTimeOffset.UtcNow, day,
            "regular", "committed", null, null, [], null, "Bir", null));
        person.ApplyFollowUp(new FollowUp(Guid.Empty, person.Id, Guid.CreateVersion7(), null, DateTimeOffset.UtcNow, day,
            null, "considering", null, null, [], day.AddDays(3), "İki", null));

        Assert.Equal("regular", person.Engagement);
        Assert.Equal("considering", person.ParticipationTendency);
        Assert.Equal(day.AddDays(3), person.NextFollowUpOn);
        Assert.Throws<DomainException>(() => person.ApplyFollowUp(new FollowUp(Guid.Empty, Guid.CreateVersion7(), Guid.CreateVersion7(), null,
            DateTimeOffset.UtcNow, day, null, null, null, null, [], null, "Başka", null)));
    }
}
