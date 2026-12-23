using Microsoft.AspNetCore.DataProtection;
using ExportDocTrackerPlatform.BLL.Services;

namespace ExportDocTrackerPlatform.Services
{
    public class DataProtectionSecretProtector : ISecretProtector
    {
        private readonly IDataProtector _protector;

        public DataProtectionSecretProtector(IDataProtectionProvider provider)
        {
            _protector = provider.CreateProtector("FABRIVA.TotpSecret.v1");
        }

        public string Protect(string plaintext) => _protector.Protect(plaintext);

        public string Unprotect(string protectedValue) => _protector.Unprotect(protectedValue);
    }
}
