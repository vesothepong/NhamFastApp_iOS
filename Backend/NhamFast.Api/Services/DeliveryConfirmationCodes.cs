using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;

namespace NhamFast.Api.Services;

public sealed class DeliveryConfirmationCodes
{
    private readonly IDataProtector protector;

    public DeliveryConfirmationCodes(IDataProtectionProvider provider) =>
        protector = provider.CreateProtector("NhamFast.DeliveryConfirmation.v1");

    public string Generate() => RandomNumberGenerator.GetInt32(0, 10_000).ToString("D4");

    public string Protect(string code) => protector.Protect(code);

    public string Reveal(string protectedCode) => protector.Unprotect(protectedCode);

    public bool Matches(string protectedCode, string submittedCode)
    {
        try
        {
            var expected = Encoding.UTF8.GetBytes(Reveal(protectedCode));
            var actual = Encoding.UTF8.GetBytes(submittedCode);
            return expected.Length == actual.Length &&
                CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
