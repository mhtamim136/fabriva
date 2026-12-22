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
            if (order != null && !extractedText.Contains(order.order_number, StringComparison.OrdinalIgnoreCase))
            {
                return Fail($"PDF content mismatch: expected order number '{order.order_number}' was not found.");
            }

            if (order != null && (docType == DocumentType.LC || docType == DocumentType.CommercialInvoice))
            {
                if (!ContainsAmount(extractedText, order.total_amount))
                {
                    return Fail($"PDF content mismatch: expected contract amount {order.total_amount:N2} does not match uploaded {docType}.");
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
                if (!extractedText.Contains(shipment.bl_number, StringComparison.OrdinalIgnoreCase))
                {
                    return Fail($"PDF content mismatch: expected Bill of Lading number '{shipment.bl_number}' was not found.");
                }
            }

            if ((docType == DocumentType.BillOfLading || docType == DocumentType.CertificateOfOrigin)
                && !string.IsNullOrWhiteSpace(shipment.vessel))
            {
                if (!extractedText.Contains(shipment.vessel, StringComparison.OrdinalIgnoreCase))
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

        private static bool ContainsAmount(string text, decimal amount)
        {
            var exactDot = amount.ToString("0.00", CultureInfo.InvariantCulture);
            var exactComma = exactDot.Replace('.', ',');
            var groupedDot = amount.ToString("N2", CultureInfo.InvariantCulture);
            var groupedComma = groupedDot.Replace('.', '|').Replace(',', '.').Replace('|', ',');

            if (text.Contains(exactDot, StringComparison.Ordinal)
                || text.Contains(exactComma, StringComparison.Ordinal)
                || text.Contains(groupedDot, StringComparison.Ordinal)
                || text.Contains(groupedComma, StringComparison.Ordinal))
            {
                return true;
            }

            if (amount == Math.Truncate(amount))
            {
                var whole = ((long)amount).ToString(CultureInfo.InvariantCulture);
                var groupedWhole = ((long)amount).ToString("N0", CultureInfo.InvariantCulture);
                return Regex.IsMatch(text, $@"(?<!\d)({Regex.Escape(whole)}|{Regex.Escape(groupedWhole)})(?!\d)");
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
