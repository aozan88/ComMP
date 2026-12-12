using ComMP.Domain.IdentityAccess;
using ComMP.Domain.People;

namespace ComMP.UnitTests;

public sealed class OtpChallengeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private static bool Eq(string a, string b) => a == b;

    [Fact]
    public void Code_is_single_use()
    {
        var c = new OtpChallenge("contact", "good", Now, TimeSpan.FromMinutes(10));
        Assert.True(c.TryConsume("good", Now.AddMinutes(1), Eq));
        Assert.False(c.TryConsume("good", Now.AddMinutes(1), Eq));
    }

    [Fact]
    public void Code_expires()
    {
        var c = new OtpChallenge("contact", "good", Now, TimeSpan.FromMinutes(10));
        Assert.False(c.TryConsume("good", Now.AddMinutes(10), Eq));
    }

    [Fact]
    public void Five_failures_lock_the_challenge()
    {
        var c = new OtpChallenge("contact", "good", Now, TimeSpan.FromMinutes(10));
        for (var i = 0; i < OtpChallenge.MaxAttempts; i++)
        {
            Assert.False(c.TryConsume("bad", Now, Eq));
        }

        Assert.False(c.TryConsume("good", Now, Eq));
    }

    [Theory]
    [InlineData(" Ayse@Example.TEST ", ContactKind.Email, "ayse@example.test")]
    [InlineData("+90 (555) 000-00-01", ContactKind.Phone, "+905550000001")]
    public void Contacts_are_normalized(string input, ContactKind kind, string expected)
    {
        var (k, v) = ContactPoint.Parse(input);
        Assert.Equal(kind, k);
        Assert.Equal(expected, v);
    }
}
