using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IReferencePriceAnomalyService
    {
        string? CheckInvoiceAnomaly(string extractedText, string? destinationCountry, decimal? invoiceTotal, int? quantityPcs);
    }

    /// <summary>
    /// Compares Commercial Invoice unit prices against real 2023 UN Comtrade mirror-import averages
    /// (Bangladesh partnerCode=50) stored in reference-data/comtrade_unit_prices.json.
    /// Flags extreme outliers for manual review; never blocks upload.
    /// </summary>
    public class ReferencePriceAnomalyService : IReferencePriceAnomalyService
    {
        private static readonly Regex HsCodeRegex = new(
            @"(?:hs\s*code|h\.?s\.?\s*no\.?)\s*[:\-]?\s*(\d{4})\.?(\d{2})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex UnitPriceRegex = new(
            @"(?:unit\s+price|price\s*/\s*pc|fob\s+unit\s+price)\s*[:\-]?\s*(?:USD|\$)?\s*(\d+(?:\.\d{1,4})?)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly List<ReferenceEntry> _entries;
        private readonly decimal _minRatio;
        private readonly decimal _maxRatio;
        private readonly int _year;

        public ReferencePriceAnomalyService() : this(ResolveDefaultDatasetPath())
        {
        }

        public ReferencePriceAnomalyService(string? jsonPath)
        {
            _entries = new List<ReferenceEntry>();
            _minRatio = 0.40m;
            _maxRatio = 3.00m;
            _year = 2023;

            if (string.IsNullOrWhiteSpace(jsonPath) || !File.Exists(jsonPath))
            {
                return;
            }

            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
                var root = doc.RootElement;
                if (root.TryGetProperty("year", out var yr) && yr.TryGetInt32(out var y))
                {
                    _year = y;
                }
                if (root.TryGetProperty("thresholds", out var th))
                {
                    if (th.TryGetProperty("min_ratio_vs_avg", out var minP) && minP.TryGetDecimal(out var minV))
                    {
                        _minRatio = minV;
                    }
                    if (th.TryGetProperty("max_ratio_vs_avg", out var maxP) && maxP.TryGetDecimal(out var maxV))
                    {
                        _maxRatio = maxV;
                    }
                }
                if (root.TryGetProperty("entries", out var entries) && entries.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in entries.EnumerateArray())
                    {
                        var hs = el.GetProperty("hs_code").GetString() ?? string.Empty;
                        var dest = el.GetProperty("destination_country").GetString() ?? string.Empty;
                        var avg = el.GetProperty("avg_unit_price_usd").GetDecimal();
                        if (!string.IsNullOrWhiteSpace(hs) && !string.IsNullOrWhiteSpace(dest) && avg > 0)
                        {
                            _entries.Add(new ReferenceEntry(hs, dest, avg));
                        }
                    }
                }
            }
            catch
            {
                // Keep service fail-safe if optional dataset is missing or malformed.
            }
        }

        public string? CheckInvoiceAnomaly(string extractedText, string? destinationCountry, decimal? invoiceTotal, int? quantityPcs)
        {
            if (_entries.Count == 0 || string.IsNullOrWhiteSpace(extractedText) || string.IsNullOrWhiteSpace(destinationCountry))
            {
                return null;
            }

            var hsMatch = HsCodeRegex.Match(extractedText);
            if (!hsMatch.Success)
            {
                return null;
            }
            var hsCode = hsMatch.Groups[1].Value + hsMatch.Groups[2].Value;

            decimal unitPrice;
            var upMatch = UnitPriceRegex.Match(extractedText);
            if (upMatch.Success && decimal.TryParse(upMatch.Groups[1].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var explicitPrice) && explicitPrice > 0)
            {
                unitPrice = explicitPrice;
            }
            else if (invoiceTotal.HasValue && quantityPcs.HasValue && quantityPcs.Value > 0 && invoiceTotal.Value > 0)
            {
                unitPrice = Math.Round(invoiceTotal.Value / quantityPcs.Value, 4);
            }
            else
            {
                return null;
            }

            var reference = _entries.FirstOrDefault(e =>
                string.Equals(e.HsCode, hsCode, StringComparison.OrdinalIgnoreCase)
                && string.Equals(e.DestinationCountry, destinationCountry.Trim(), StringComparison.OrdinalIgnoreCase));

            if (reference == null)
            {
                return null;
            }

            var ratio = unitPrice / reference.AvgUnitPriceUsd;
            if (ratio < _minRatio || ratio > _maxRatio)
            {
                var bandLow = Math.Round(reference.AvgUnitPriceUsd * _minRatio, 2);
                var bandHigh = Math.Round(reference.AvgUnitPriceUsd * _maxRatio, 2);
                return $"Unusual unit price anomaly: USD {unitPrice:N2}/pc for HS {hsCode} to {reference.DestinationCountry} is outside expected band USD {bandLow:N2}-{bandHigh:N2} (UN Comtrade {_year} avg USD {reference.AvgUnitPriceUsd:N2}/pc; manual review required).";
            }

            return null;
        }

        private static string? ResolveDefaultDatasetPath()
        {
            var candidates = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "reference-data", "comtrade_unit_prices.json"),
                Path.Combine(Directory.GetCurrentDirectory(), "reference-data", "comtrade_unit_prices.json"),
                Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "reference-data", "comtrade_unit_prices.json"))
            };

            return candidates.FirstOrDefault(File.Exists);
        }

        private sealed record ReferenceEntry(string HsCode, string DestinationCountry, decimal AvgUnitPriceUsd);
    }
}
