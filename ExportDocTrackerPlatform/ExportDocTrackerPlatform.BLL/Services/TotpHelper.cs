using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace ExportDocTrackerPlatform.BLL.Services
{
    /// <summary>
    /// RFC 6238 TOTP (HMAC-SHA1, 6 digits, 30-second step) and RFC 4648 Base32 helper.
    /// </summary>
    public static class TotpHelper
    {
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        private const int DefaultPeriodSeconds = 30;
        private const int DefaultDigits = 6;

        public static string GenerateBase32Secret(int byteLength = 20)
        {
            var bytes = RandomNumberGenerator.GetBytes(byteLength);
            return Base32Encode(bytes);
        }

        public static string BuildOtpAuthUri(string issuer, string accountEmail, string base32Secret)
        {
            var encodedIssuer = Uri.EscapeDataString(issuer);
            var encodedAccount = Uri.EscapeDataString(accountEmail);
            return $"otpauth://totp/{encodedIssuer}:{encodedAccount}?secret={base32Secret}&issuer={encodedIssuer}&digits={DefaultDigits}&period={DefaultPeriodSeconds}";
        }

        public static string ComputeCode(string base32Secret, DateTime utcNow, int periodSeconds = DefaultPeriodSeconds)
        {
            var key = Base32Decode(base32Secret);
            var counter = new DateTimeOffset(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc)).ToUnixTimeSeconds() / periodSeconds;
            return ComputeHotp(key, counter);
        }

        public static bool VerifyCode(string base32Secret, string? code, DateTime utcNow, int allowedDriftSteps = 1)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return false;
            }

            var cleaned = code.Trim().Replace(" ", string.Empty).Replace("-", string.Empty);
            if (cleaned.Length != DefaultDigits || !cleaned.All(char.IsAsciiDigit))
            {
                return false;
            }

            byte[] key;
            try
            {
                key = Base32Decode(base32Secret);
            }
            catch
            {
                return false;
            }

            var currentStep = new DateTimeOffset(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc)).ToUnixTimeSeconds() / DefaultPeriodSeconds;
            var candidateBytes = Encoding.ASCII.GetBytes(cleaned);

            for (var offset = -allowedDriftSteps; offset <= allowedDriftSteps; offset++)
            {
                var step = currentStep + offset;
                if (step < 0)
                {
                    continue;
                }

                var expected = Encoding.ASCII.GetBytes(ComputeHotp(key, step));
                if (CryptographicOperations.FixedTimeEquals(candidateBytes, expected))
                {
                    return true;
                }
            }

            return false;
        }

        private static string ComputeHotp(byte[] key, long counter)
        {
            Span<byte> counterBytes = stackalloc byte[8];
            BinaryPrimitives.WriteInt64BigEndian(counterBytes, counter);

            using var hmac = new HMACSHA1(key);
            var hash = hmac.ComputeHash(counterBytes.ToArray());
            var offset = hash[^1] & 0x0F;
            var binaryCode =
                ((hash[offset] & 0x7F) << 24)
                | (hash[offset + 1] << 16)
                | (hash[offset + 2] << 8)
                | hash[offset + 3];

            var otp = binaryCode % 1_000_000;
            return otp.ToString("D6");
        }

        public static string Base32Encode(byte[] data)
        {
            if (data.Length == 0)
            {
                return string.Empty;
            }

            var output = new StringBuilder((data.Length * 8 + 4) / 5);
            int buffer = data[0];
            int next = 1;
            int bitsLeft = 8;

            while (bitsLeft > 0 || next < data.Length)
            {
                if (bitsLeft < 5)
                {
                    if (next < data.Length)
                    {
                        buffer <<= 8;
                        buffer |= data[next++] & 0xFF;
                        bitsLeft += 8;
                    }
                    else
                    {
                        int pad = 5 - bitsLeft;
                        buffer <<= pad;
                        bitsLeft += pad;
                    }
                }

                int index = 0x1F & (buffer >> (bitsLeft - 5));
                bitsLeft -= 5;
                output.Append(Base32Alphabet[index]);
            }

            return output.ToString();
        }

        public static byte[] Base32Decode(string base32)
        {
            var cleaned = base32.Trim().TrimEnd('=').Replace(" ", string.Empty).ToUpperInvariant();
            if (cleaned.Length == 0)
            {
                return [];
            }

            var output = new List<byte>(cleaned.Length * 5 / 8);
            int buffer = 0;
            int bitsLeft = 0;

            foreach (var c in cleaned)
            {
                var val = Base32Alphabet.IndexOf(c);
                if (val < 0)
                {
                    throw new FormatException($"Invalid Base32 character '{c}'.");
                }

                buffer <<= 5;
                buffer |= val & 0x1F;
                bitsLeft += 5;

                if (bitsLeft >= 8)
                {
                    output.Add((byte)((buffer >> (bitsLeft - 8)) & 0xFF));
                    bitsLeft -= 8;
                }
            }

            return output.ToArray();
        }
    }
}
