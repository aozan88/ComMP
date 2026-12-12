using System.Security.Cryptography;
using System.Text;
using ComMP.Application.IdentityAccess;
using Microsoft.Extensions.Options;

namespace ComMP.Infrastructure.IdentityAccess;

internal sealed class HmacSecretHasher(IOptions<AuthOptions> options) : ISecretHasher
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(options.Value.HashKey);

    public string Hash(string purpose, string value)
    {
        var data = Encoding.UTF8.GetBytes(purpose + "\n" + value);
        return Convert.ToHexStringLower(HMACSHA256.HashData(_key, data));
    }

    public bool FixedTimeEquals(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));

    public string NewToken() => Base64Url(RandomNumberGenerator.GetBytes(32));

    public string NewNumericCode(int digits)
    {
        var sb = new StringBuilder(digits);
        for (var i = 0; i < digits; i++)
        {
            sb.Append((char)('0' + RandomNumberGenerator.GetInt32(10)));
        }

        return sb.ToString();
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
