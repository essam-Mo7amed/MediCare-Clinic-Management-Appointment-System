using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MediCare.Services.Security;

public sealed class RecoveryCredentials
{
    private readonly byte[] key;
    public RecoveryCredentials(string hashKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hashKey);
        key = Encoding.UTF8.GetBytes(hashKey);
    }

    public static string NewCode() =>
        RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);

    public string CodeDigest(Guid requestId, string code) =>
        Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes($"{requestId:N}:{code}")));

    public static string ProofDigest(string proof) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(proof)));

    public static bool Matches(string candidateDigest, string storedDigest) =>
        CryptographicOperations.FixedTimeEquals(Convert.FromHexString(candidateDigest), Convert.FromHexString(storedDigest));
}
