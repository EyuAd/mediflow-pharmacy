using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using MediFlow.Application.Identity;

namespace MediFlow.Infrastructure.Identity;

public sealed class Argon2PasswordHasher : IPasswordHasher
{
    private const int DegreeOfParallelism = 2;
    private const int Iterations = 3;
    private const int MemorySizeKb = 65536;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Derive(password, salt, Iterations, MemorySizeKb, DegreeOfParallelism);

        return string.Join('$',
            "argon2id",
            "1",
            MemorySizeKb.ToString(CultureInfo.InvariantCulture),
            Iterations.ToString(CultureInfo.InvariantCulture),
            DegreeOfParallelism.ToString(CultureInfo.InvariantCulture),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    public bool Verify(string password, string encodedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(encodedHash))
        {
            return false;
        }

        try
        {
            var parts = encodedHash.Split('$');
            if (parts.Length != 7 || parts[0] != "argon2id" || parts[1] != "1")
            {
                return false;
            }

            var memory = int.Parse(parts[2], CultureInfo.InvariantCulture);
            var iterations = int.Parse(parts[3], CultureInfo.InvariantCulture);
            var parallelism = int.Parse(parts[4], CultureInfo.InvariantCulture);
            var salt = Convert.FromBase64String(parts[5]);
            var expected = Convert.FromBase64String(parts[6]);
            var actual = Derive(password, salt, iterations, memory, parallelism);

            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    private static byte[] Derive(string password, byte[] salt, int iterations, int memory, int parallelism)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            Iterations = iterations,
            MemorySize = memory,
            DegreeOfParallelism = parallelism,
        };

        return argon2.GetBytes(HashSize);
    }
}

