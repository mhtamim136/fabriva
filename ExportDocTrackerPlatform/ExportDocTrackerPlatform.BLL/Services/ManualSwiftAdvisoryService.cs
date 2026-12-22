using System.Text.RegularExpressions;

namespace ExportDocTrackerPlatform.BLL.Services
{
    // Placeholder adapter ready to be replaced by a live SWIFT MT700 / ISO 20022 connector later.
    public class ManualSwiftAdvisoryService : ISwiftAdvisoryService
    {
        private static readonly Regex BicPattern = new("^[A-Z]{6}[A-Z0-9]{2}([A-Z0-9]{3})?$", RegexOptions.Compiled);

        public string VerificationModeLabel => "Manual Bank Verification (No live SWIFT network)";

        public bool IsValidBicFormat(string? bic)
        {
            if (string.IsNullOrWhiteSpace(bic))
            {
                return false;
            }

            return BicPattern.IsMatch(NormalizeBic(bic));
        }

        public string NormalizeBic(string bic) => bic.Trim().ToUpperInvariant();
    }
}
