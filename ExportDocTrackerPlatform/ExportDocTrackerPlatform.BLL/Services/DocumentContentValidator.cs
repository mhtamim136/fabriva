using ExportDocTrackerPlatform.DAL.Model;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class DocumentContentValidator : IDocumentContentValidator
    {
        private static readonly Regex SwiftExpiryRegex = new(@":31D:[^0-9]*(\d{6})", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public DocumentContentCheckResult Validate(DocumentType docType, Shipment shipment, string extractedText)
        {
            var alnumCount = extractedText.Count(char.IsLetterOrDigit);
            if (string.IsNullOrWhiteSpace(extractedText) || alnumCount < 20)
            {
                return new DocumentContentCheckResult
                {
                    IsValid = true,
                    RequiresManualReview = true,
                    Note = "Manual review required: PDF contains no readable text (scanned or image PDF)."
                };
            }

            var order = shipment.ExportOrder;
            if (order != null && !ContainsTokenExact(extractedText, order.order_number))
            {
                return Fail($"PDF content mismatch: expected order number '{order.order_number}' was not found.");
            }

            if (order != null && (docType == DocumentType.LC || docType == DocumentType.CommercialInvoice))
            {
                var expectedAmount = docType == DocumentType.CommercialInvoice && shipment.shipment_amount.HasValue
                    ? shipment.shipment_amount.Value
                    : order.total_amount;

                if (!ContainsAmountExact(extractedText, expectedAmount))
                {
                    return Fail($"PDF content mismatch: expected amount {expectedAmount:N2} does not match uploaded {docType}.");
                }
            }

            if (docType == DocumentType.LC)
            {
                var expiryMatch = SwiftExpiryRegex.Match(extractedText);
                if (expiryMatch.Success && DateTime.TryParseExact(
                    expiryMatch.Groups[1].Value,
                    "yyMMdd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var expiryDate))
                {
                    if (expiryDate.Date < DateTime.UtcNow.Date)
                    {
                        return Fail($"LC rejected: expiry date {expiryDate:yyyy-MM-dd} is already in the past.");
                    }
                }
            }

            if (docType == DocumentType.BillOfLading && !string.IsNullOrWhiteSpace(shipment.bl_number))
            {
                if (!ContainsTokenExact(extractedText, shipment.bl_number))
                {
                    return Fail($"PDF content mismatch: expected Bill of Lading number '{shipment.bl_number}' was not found.");
                }
            }

            if ((docType == DocumentType.BillOfLading || docType == DocumentType.CertificateOfOrigin)
                && !string.IsNullOrWhiteSpace(shipment.vessel))
            {
                if (!ContainsTokenExact(extractedText, shipment.vessel))
                {
                    return Fail($"PDF content mismatch: expected vessel '{shipment.vessel}' was not found.");
                }
            }

            return new DocumentContentCheckResult
            {
                IsValid = true,
                RequiresManualReview = false,
                Note = "Automated PDF content cross-check passed."
            };
        }

        public static bool ContainsTokenExact(string text, string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            // Token boundary prevents ORD-1 matching ORD-10 or BL-12 matching BL-123.
            var pattern = $@"(?<![A-Za-z0-9-]){Regex.Escape(token.Trim())}(?![A-Za-z0-9-])";
            return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase);
        }

        public static bool ContainsAmountExact(string text, decimal amount)
        {
            var exactDot = amount.ToString("0.00", CultureInfo.InvariantCulture);
            var exactComma = exactDot.Replace('.', ',');
            var groupedDot = amount.ToString("N2", CultureInfo.InvariantCulture);
            var groupedComma = groupedDot.Replace('.', '|').Replace(',', '.').Replace('|', ',');

            var variants = new[] { exactDot, exactComma, groupedDot, groupedComma }
                .Distinct(StringComparer.Ordinal)
                .Select(Regex.Escape);

            // Digit boundary prevents 500.00 matching inside 1500.00 or 500.001.
            var decimalPattern = $@"(?<![\d.,])({string.Join('|', variants)})(?![\d])";
            if (Regex.IsMatch(text, decimalPattern))
            {
                return true;
            }

            if (amount == Math.Truncate(amount))
            {
                var whole = ((long)amount).ToString(CultureInfo.InvariantCulture);
                var groupedWhole = ((long)amount).ToString("N0", CultureInfo.InvariantCulture);
                return Regex.IsMatch(text, $@"(?<![\d.,])({Regex.Escape(whole)}|{Regex.Escape(groupedWhole)})(?![\d])");
            }

            return false;
        }

        private static DocumentContentCheckResult Fail(string message) => new()
        {
            IsValid = false,
            ErrorMessage = message,
            RequiresManualReview = false
        };
    }
}
