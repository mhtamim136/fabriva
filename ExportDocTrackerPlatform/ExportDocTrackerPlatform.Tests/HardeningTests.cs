using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.Tests;

public class HardeningTests
{
    private readonly DocumentContentValidator _validator = new();

    [Fact]
    public void TotpHelper_ValidCodeWithinWindow_PassesAndWrongCodeFails()
    {
        var secret = TotpHelper.GenerateBase32Secret();
        var now = new DateTime(2026, 12, 23, 15, 30, 0, DateTimeKind.Utc);
        var code = TotpHelper.ComputeCode(secret, now);

        Assert.Equal(6, code.Length);
        Assert.True(TotpHelper.VerifyCode(secret, code, now));
        Assert.True(TotpHelper.VerifyCode(secret, code, now.AddSeconds(25)));
        Assert.False(TotpHelper.VerifyCode(secret, code, now.AddMinutes(5)));
        Assert.False(TotpHelper.VerifyCode(secret, "000000", now) && code != "000000");

        var uri = TotpHelper.BuildOtpAuthUri("FABRIVA", "test@example.com", secret);
        Assert.StartsWith("otpauth://totp/FABRIVA:test%40example.com?secret=", uri);
    }

    [Fact]
    public void RowVersionHelper_MissingInvalidStaleAndMatch()
    {
        var current = new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 };
        var currentB64 = Convert.ToBase64String(current);
        var staleB64 = Convert.ToBase64String(new byte[] { 0, 0, 0, 0, 0, 0, 0, 2 });

        Assert.Equal(400, RowVersionHelper.Validate(null, current).StatusCode);
        Assert.Equal(400, RowVersionHelper.Validate("", current).StatusCode);
        Assert.Equal(400, RowVersionHelper.Validate("not-valid-base64!!!", current).StatusCode);
        Assert.Equal(409, RowVersionHelper.Validate(staleB64, current).StatusCode);

        var ok = RowVersionHelper.Validate(currentB64, current);
        Assert.True(ok.IsValid);
        Assert.Equal(200, ok.StatusCode);
    }

    [Fact]
    public void PaginationHelper_ClampsBoundsAndComputesTotalPages()
    {
        var (p1, ps1) = PaginationHelper.Normalize(0, -5);
        Assert.Equal(1, p1);
        Assert.Equal(PaginationHelper.DefaultPageSize, ps1);

        var (_, psMax) = PaginationHelper.Normalize(2, 500);
        Assert.Equal(PaginationHelper.MaxPageSize, psMax);

        var paged = PaginationHelper.Create(new List<string> { "a", "b" }, 1, 20, 45);
        Assert.Equal(3, paged.totalPages);
        Assert.Equal(45, paged.totalCount);

        var empty = PaginationHelper.Create(new List<string>(), 1, 20, 0);
        Assert.Equal(0, empty.totalPages);
    }

    [Fact]
    public void ExtractMetrics_MatchesSampleInvoicePackingListAndBillOfLading()
    {
        var ciText = "COMMERCIAL INVOICE 250 cartons Net weight 2,500 kg Gross weight 2,750 kg 10,000 pcs 48,000.00";
        var plText = "PACKING LIST 50 2,000 500 550 TOTAL: 250 cartons 10,000 pcs Net 2,500 kg Gross 2,750 kg";
        var blText = "BILL OF LADING 250 cartons Said to contain 10,000 pieces CLEAN ON BOARD 2,750.000 kg 24.000 CBM";

        var ci = _validator.ExtractMetrics(DocumentType.CommercialInvoice, ciText);
        Assert.Equal(250, ci.Cartons);
        Assert.Equal(10000, ci.QuantityPcs);
        Assert.Equal(2500m, ci.NetWeightKg);
        Assert.Equal(2750m, ci.GrossWeightKg);

        var pl = _validator.ExtractMetrics(DocumentType.PackingList, plText);
        Assert.Equal(250, pl.Cartons);
        Assert.Equal(10000, pl.QuantityPcs);
        Assert.Equal(2500m, pl.NetWeightKg);
        Assert.Equal(2750m, pl.GrossWeightKg);

        var bl = _validator.ExtractMetrics(DocumentType.BillOfLading, blText);
        Assert.Equal(250, bl.Cartons);
        Assert.Equal(10000, bl.QuantityPcs);
        Assert.Null(bl.NetWeightKg);
        Assert.Equal(2750m, bl.GrossWeightKg);
    }

    [Fact]
    public void CompareCrossDocumentMetrics_NoFalsePositiveWhenBlLacksNetWeight_AndCatchesMismatch()
    {
        var ciDoc = new Document
        {
            document_type = DocumentType.CommercialInvoice,
            is_replaced = false,
            extracted_cartons = 250,
            extracted_quantity_pcs = 10000,
            extracted_net_weight_kg = 2500m,
            extracted_gross_weight_kg = 2750m
        };

        var matchingBl = new DocumentMetrics { Cartons = 250, QuantityPcs = 10000, GrossWeightKg = 2750m, NetWeightKg = null };
        Assert.Empty(_validator.CompareCrossDocumentMetrics(DocumentType.BillOfLading, matchingBl, new[] { ciDoc }));

        var mismatchPl = new DocumentMetrics { Cartons = 240, QuantityPcs = 9500, GrossWeightKg = 2600m, NetWeightKg = 2400m };
        var mismatches = _validator.CompareCrossDocumentMetrics(DocumentType.PackingList, mismatchPl, new[] { ciDoc });
        Assert.Equal(4, mismatches.Count);
        Assert.Contains(mismatches, m => m.Contains("Quantity mismatch"));
        Assert.Contains(mismatches, m => m.Contains("Carton mismatch"));
        Assert.Contains(mismatches, m => m.Contains("Net weight mismatch"));
        Assert.Contains(mismatches, m => m.Contains("Gross weight mismatch"));
    }

    [Fact]
    public void CompareCrossDocumentMetrics_IgnoresReplacedSiblings()
    {
        var replaced = new Document
        {
            document_type = DocumentType.CommercialInvoice,
            is_replaced = true,
            extracted_cartons = 100,
            extracted_quantity_pcs = 1000
        };
        var current = new DocumentMetrics { Cartons = 250, QuantityPcs = 10000 };
        Assert.Empty(_validator.CompareCrossDocumentMetrics(DocumentType.PackingList, current, new[] { replaced }));
    }

    [Fact]
    public void PdfOcrFallbackTextExtractor_ReadsTextFromScannedImagePdf()
    {
        var fixturePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "postman", "07_Commercial_Invoice_SCANNED_OCR.pdf"));
        Assert.True(File.Exists(fixturePath), $"Missing OCR fixture at {fixturePath}");

        var extractor = new ExportDocTrackerPlatform.DAL.External.PdfOcrFallbackTextExtractor();
        var text = extractor.ExtractNormalizedText(() => File.OpenRead(fixturePath));

        Assert.Contains("EXP-2027-0142", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("48,000.00", text);

        var metrics = _validator.ExtractMetrics(DocumentType.CommercialInvoice, text);
        Assert.Equal(250, metrics.Cartons);
        Assert.Equal(10000, metrics.QuantityPcs);
        Assert.Equal(2500m, metrics.NetWeightKg);
        Assert.Equal(2750m, metrics.GrossWeightKg);
    }

    [Fact]
    public void PdfOcrFallbackTextExtractor_BlankScannedPdf_ReturnsEmptyForNeedsReview()
    {
        var fixturePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "postman", "sample-scanned.pdf"));
        Assert.True(File.Exists(fixturePath), $"Missing blank fixture at {fixturePath}");

        var extractor = new ExportDocTrackerPlatform.DAL.External.PdfOcrFallbackTextExtractor();
        var text = extractor.ExtractNormalizedText(() => File.OpenRead(fixturePath));
        Assert.True(text.Count(char.IsLetterOrDigit) < 20);
    }

    [Fact]
    public void RecoveryCodes_GenerateUniqueAndHashDeterministically()
    {
        var codes = AuthService.GenerateRecoveryCodes(8);
        Assert.Equal(8, codes.Count);
        Assert.Equal(8, codes.Distinct().Count());
        Assert.All(codes, c => Assert.Matches(@"^[A-Z2-9]{5}-[A-Z2-9]{5}$", c));

        var h1 = AuthService.HashRecoveryCode(codes[0]);
        var h2 = AuthService.HashRecoveryCode(codes[0].ToLowerInvariant().Replace("-", " "));
        Assert.Equal(h1, h2);
        Assert.Equal(64, h1.Length);
    }

    [Fact]
    public void ReferencePriceAnomalyService_UsesRealComtradeDataAndFlagsOutliers()
    {
        var svc = new ReferencePriceAnomalyService();

        // Real 2023 UN Comtrade avg for HS 610910 -> Sweden is $2.45/pc (band $0.98 - $7.35)
        var normal = svc.CheckInvoiceAnomaly("HS CODE 6109.10 UNIT PRICE USD 4.80", "Sweden", 48000m, 10000);
        Assert.Null(normal);

        var underInvoiced = svc.CheckInvoiceAnomaly("HS CODE 6109.10 UNIT PRICE USD 0.50", "Sweden", 5000m, 10000);
        Assert.NotNull(underInvoiced);
        Assert.Contains("Unusual unit price anomaly", underInvoiced);
        Assert.Contains("UN Comtrade 2023", underInvoiced);

        var overInvoiced = svc.CheckInvoiceAnomaly("HS CODE 6109.10", "Sweden", 120000m, 10000);
        Assert.NotNull(overInvoiced);
        Assert.Contains("12.00", overInvoiced);

        // Unknown partner country safely skips without false positive
        var unknown = svc.CheckInvoiceAnomaly("HS CODE 6109.10 UNIT PRICE USD 0.10", "Mars", 1000m, 10000);
        Assert.Null(unknown);
    }
}
