using ExportDocTrackerPlatform.DAL.Model;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class DocumentContentValidator : IDocumentContentValidator
    {
        private static readonly Regex SwiftExpiryRegex = new(@":31D:[^0-9]*(\d{6})", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Matches explicit total/amount labels while skipping currency tags and separators.
        private static readonly Regex LabeledTotalRegex = new(
            @"(?:grand\s+total|total\s+amount|invoice\s+total|net\s+total|total\s+value|total\s+fob(?:\s+value)?|total\s+cif(?:\s+value)?|lc\s+amount|amount\s+payable|:32B:)\s*[:\-]?\s*(?:USD|EUR|GBP|BDT|SEK|\$|€|£)?\s*(\d{1,3}(?:,\d{3})+(?:\.\d{2})?|\d+(?:\.\d{2})?)(?![\d]|,\d{1,3}|\.\d{1,3})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex CartonsRegex = new(
            @"(?<![\d.,])(\d{1,3}(?:,\d{3})*|\d+)\s*(?:cartons?|ctns?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex QuantityPcsRegex = new(
            @"(?<![\d.,])(\d{1,3}(?:,\d{3})*|\d+)\s*(?:pcs|pieces?|units?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex NetWeightRegex = new(
            @"net(?:\s+wt\.?|\s+weight)?\s*[:\-]?\s*(\d{1,3}(?:,\d{3})*(?:\.\d{1,3})?|\d+(?:\.\d{1,3})?)\s*(?:kgs?|kilos?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex GrossWeightRegex = new(
            @"gross(?:\s+wt\.?|\s+weight)?\s*[:\-]?\s*(\d{1,3}(?:,\d{3})*(?:\.\d{1,3})?|\d+(?:\.\d{1,3})?)\s*(?:kgs?|kilos?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex GenericKgRegex = new(
            @"(?<![\d.,])(\d{1,3}(?:,\d{3})*(?:\.\d{1,3})?|\d+(?:\.\d{1,3})?)\s*kgs?\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public DocumentContentCheckResult Validate(DocumentType docType, Shipment shipment, string extractedText, decimal otherShipmentsTotal = 0m)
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
                var contractCap = shipment.lc_amount ?? order.total_amount;
                decimal expectedAmount;

                if (docType == DocumentType.CommercialInvoice)
                {
                    if (shipment.lc_amount.HasValue && shipment.lc_partial_shipment_allowed == false)
                    {
                        expectedAmount = shipment.lc_amount.Value;
                    }
                    else if (shipment.shipment_amount.HasValue)
                    {
                        if (otherShipmentsTotal + shipment.shipment_amount.Value > contractCap)
                        {
                            return Fail($"Cumulative shipment amount ({otherShipmentsTotal + shipment.shipment_amount.Value:N2}) exceeds LC/contract limit ({contractCap:N2}).");
                        }

                        expectedAmount = shipment.shipment_amount.Value;
                    }
                    else
                    {
                        expectedAmount = contractCap;
                    }
                }
                else
                {
                    expectedAmount = contractCap;
                }

                if (TryExtractLabeledTotal(extractedText, out var extractedTotal))
                {
                    if (extractedTotal != expectedAmount)
                    {
                        return Fail($"PDF content mismatch: extracted total {extractedTotal:N2} does not match expected {expectedAmount:N2} for {docType}.");
                    }
                }
                else if (!ContainsAmountExact(extractedText, expectedAmount))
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
                        return Fail($"LC expiry date {expiryDate:yyyy-MM-dd} is already in the past.");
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
                Note = "Automated PDF content pre-check passed (SystemDataMatched — manual attestation still required)."
            };
        }

        public static bool TryExtractLabeledTotal(string text, out decimal total)
        {
            total = 0m;
            var matches = LabeledTotalRegex.Matches(text);
            if (matches.Count == 0)
            {
                return false;
            }

            // Use the last labeled total (e.g. Grand Total over subtotal).
            var raw = matches[^1].Groups[1].Value.Replace(",", string.Empty);
            return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out total);
        }

        public static bool ContainsTokenExact(string text, string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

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

            // Prevent matching 50,000.00 inside 50,000,000.00 or 150,000.00.
            var decimalPattern = $@"(?<![\d.,])({string.Join('|', variants)})(?![\d]|,\d|\.\d)";
            if (Regex.IsMatch(text, decimalPattern))
            {
                return true;
            }

            if (amount == Math.Truncate(amount))
            {
                var whole = ((long)amount).ToString(CultureInfo.InvariantCulture);
                var groupedWhole = ((long)amount).ToString("N0", CultureInfo.InvariantCulture);
                // Prevent matching 50,000 inside 50,000,000.00 or 50,000.50.
                return Regex.IsMatch(text, $@"(?<![\d.,])({Regex.Escape(whole)}|{Regex.Escape(groupedWhole)})(?![\d]|,\d{{1,3}}|\.\d{{1,3}})");
            }

            return false;
        }

        public DocumentMetrics ExtractMetrics(DocumentType docType, string extractedText)
        {
            if (string.IsNullOrWhiteSpace(extractedText)
                || docType is not (DocumentType.CommercialInvoice or DocumentType.PackingList or DocumentType.BillOfLading))
            {
                return new DocumentMetrics();
            }

            var metrics = new DocumentMetrics
            {
                Cartons = TryExtractLastInt(CartonsRegex, extractedText),
                QuantityPcs = TryExtractLastInt(QuantityPcsRegex, extractedText),
                NetWeightKg = TryExtractLastDecimal(NetWeightRegex, extractedText),
                GrossWeightKg = TryExtractLastDecimal(GrossWeightRegex, extractedText)
            };

            if (!metrics.GrossWeightKg.HasValue && docType == DocumentType.BillOfLading)
            {
                metrics.GrossWeightKg = TryExtractLastDecimal(GenericKgRegex, extractedText);
            }

            return metrics;
        }

        public List<string> CompareCrossDocumentMetrics(
            DocumentType docType,
            DocumentMetrics current,
            IEnumerable<Document> siblingDocs)
        {
            return CompareCrossDocumentMetricsDetailed(docType, current, siblingDocs)
                .Select(m => m.Message)
                .ToList();
        }

        public List<CrossDocMismatch> CompareCrossDocumentMetricsDetailed(
            DocumentType docType,
            DocumentMetrics current,
            IEnumerable<Document> siblingDocs)
        {
            var discrepancies = new List<CrossDocMismatch>();
            if (docType is not (DocumentType.CommercialInvoice or DocumentType.PackingList or DocumentType.BillOfLading))
            {
                return discrepancies;
            }

            foreach (var sib in siblingDocs)
            {
                if (sib.is_replaced
                    || sib.document_type == docType
                    || sib.document_type is not (DocumentType.CommercialInvoice or DocumentType.PackingList or DocumentType.BillOfLading))
                {
                    continue;
                }

                if (current.QuantityPcs.HasValue && sib.extracted_quantity_pcs.HasValue
                    && current.QuantityPcs.Value != sib.extracted_quantity_pcs.Value)
                {
                    discrepancies.Add(new CrossDocMismatch(
                        sib.id,
                        sib.document_type,
                        $"Quantity mismatch: {docType} has {current.QuantityPcs.Value:N0} pcs vs {sib.document_type} {sib.extracted_quantity_pcs.Value:N0} pcs."));
                }

                if (current.Cartons.HasValue && sib.extracted_cartons.HasValue
                    && current.Cartons.Value != sib.extracted_cartons.Value)
                {
                    discrepancies.Add(new CrossDocMismatch(
                        sib.id,
                        sib.document_type,
                        $"Carton mismatch: {docType} has {current.Cartons.Value:N0} cartons vs {sib.document_type} {sib.extracted_cartons.Value:N0} cartons."));
                }

                if (current.NetWeightKg.HasValue && sib.extracted_net_weight_kg.HasValue
                    && Math.Abs(current.NetWeightKg.Value - sib.extracted_net_weight_kg.Value) > 0.01m)
                {
                    discrepancies.Add(new CrossDocMismatch(
                        sib.id,
                        sib.document_type,
                        $"Net weight mismatch: {docType} has {current.NetWeightKg.Value:N3} kg vs {sib.document_type} {sib.extracted_net_weight_kg.Value:N3} kg."));
                }

                if (current.GrossWeightKg.HasValue && sib.extracted_gross_weight_kg.HasValue
                    && Math.Abs(current.GrossWeightKg.Value - sib.extracted_gross_weight_kg.Value) > 0.01m)
                {
                    discrepancies.Add(new CrossDocMismatch(
                        sib.id,
                        sib.document_type,
                        $"Gross weight mismatch: {docType} has {current.GrossWeightKg.Value:N3} kg vs {sib.document_type} {sib.extracted_gross_weight_kg.Value:N3} kg."));
                }
            }

            return discrepancies;
        }

        private static int? TryExtractLastInt(Regex regex, string text)
        {
            var matches = regex.Matches(text);
            if (matches.Count == 0)
            {
                return null;
            }

            var raw = matches[^1].Groups[1].Value.Replace(",", string.Empty);
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : null;
        }

        private static decimal? TryExtractLastDecimal(Regex regex, string text)
        {
            var matches = regex.Matches(text);
            if (matches.Count == 0)
            {
                return null;
            }

            var raw = matches[^1].Groups[1].Value.Replace(",", string.Empty);
            return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
                ? value
                : null;
        }

        private static DocumentContentCheckResult Fail(string message) => new()
        {
            IsValid = false,
            ErrorMessage = message,
            RequiresManualReview = true
        };
    }
}
