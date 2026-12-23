using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.Tests;

public class DocumentContentValidatorTests
{
    private readonly DocumentContentValidator _validator = new();

    private static Shipment MakeShipment(
        string orderNumber = "ORD-2027-01",
        decimal orderTotal = 50000m,
        decimal? lcAmount = 50000m,
        bool? partialAllowed = true,
        decimal? shipmentAmount = null) => new()
    {
        id = Guid.NewGuid(),
        shipment_number = "SHP-TEST-01",
        lc_amount = lcAmount,
        lc_partial_shipment_allowed = partialAllowed,
        shipment_amount = shipmentAmount,
        ExportOrder = new ExportOrder
        {
            id = Guid.NewGuid(),
            order_number = orderNumber,
            total_amount = orderTotal
        }
    };

    [Fact]
    public void ContainsAmountExact_50000_DoesNotMatch_50000000()
    {
        Assert.False(DocumentContentValidator.ContainsAmountExact("Grand Total: USD 50,000,000.00", 50000m));
        Assert.False(DocumentContentValidator.ContainsAmountExact("Total: 50000000.00", 50000m));
        Assert.False(DocumentContentValidator.ContainsAmountExact("Total: 50,000.50", 50000m));
        Assert.True(DocumentContentValidator.ContainsAmountExact("Total: USD 50,000.00", 50000m));
        Assert.True(DocumentContentValidator.ContainsAmountExact("Amount 50,000 payable", 50000m));
    }

    [Fact]
    public void ContainsAmountExact_500_00_DoesNotMatch_1500_00()
    {
        Assert.False(DocumentContentValidator.ContainsAmountExact("USD 1500.00", 500.00m));
        Assert.True(DocumentContentValidator.ContainsAmountExact("USD 500.00", 500.00m));
    }

    [Fact]
    public void ContainsTokenExact_ORD1_DoesNotMatch_ORD10()
    {
        Assert.False(DocumentContentValidator.ContainsTokenExact("Order Ref: ORD-10 confirmed", "ORD-1"));
        Assert.True(DocumentContentValidator.ContainsTokenExact("Order Ref: ORD-1 confirmed", "ORD-1"));
    }

    [Fact]
    public void TryExtractLabeledTotal_PrefersLastTotalOverSubtotal()
    {
        var text = "Invoice Subtotal: USD 40,000.00 Freight: USD 10,000.00 Grand Total: USD 50,000.00";
        Assert.True(DocumentContentValidator.TryExtractLabeledTotal(text, out var total));
        Assert.Equal(50000m, total);
    }

    [Fact]
    public void Validate_LabeledTotalMismatch_FailsEvenWhenExpectedAppearsElsewhere()
    {
        var shipment = MakeShipment();
        var text = "Order ORD-2027-01 reference note 50,000.00 units Grand Total: USD 50,000,000.00";
        var res = _validator.Validate(DocumentType.CommercialInvoice, shipment, text);
        Assert.False(res.IsValid);
        Assert.Contains("50,000,000.00", res.ErrorMessage);
    }

    [Fact]
    public void Validate_CumulativePartialShipmentOverLc_Fails()
    {
        var shipment = MakeShipment(lcAmount: 50000m, partialAllowed: true, shipmentAmount: 30000m);
        var text = "Order ORD-2027-01 Commercial Invoice Total Amount: USD 30,000.00";
        var res = _validator.Validate(DocumentType.CommercialInvoice, shipment, text, otherShipmentsTotal: 25000m);
        Assert.False(res.IsValid);
        Assert.Contains("exceeds LC/contract limit", res.ErrorMessage);
    }

    [Fact]
    public void Validate_NonPartialLc_IgnoresExporterShipmentAmount()
    {
        var shipment = MakeShipment(lcAmount: 50000m, partialAllowed: false, shipmentAmount: 1000m);
        var text = "Order ORD-2027-01 Commercial Invoice Grand Total: USD 1,000.00";
        var res = _validator.Validate(DocumentType.CommercialInvoice, shipment, text);
        Assert.False(res.IsValid);
        Assert.Contains("50,000.00", res.ErrorMessage);
    }

    [Fact]
    public void Validate_ScannedPdf_FlagsNeedsManualReview()
    {
        var shipment = MakeShipment();
        var res = _validator.Validate(DocumentType.CommercialInvoice, shipment, "   ");
        Assert.True(res.IsValid);
        Assert.True(res.RequiresManualReview);
    }

    [Fact]
    public void Validate_MatchingInvoice_PassesPrecheck()
    {
        var shipment = MakeShipment(lcAmount: 50000m, partialAllowed: true, shipmentAmount: 20000m);
        var text = "Order ORD-2027-01 Commercial Invoice Grand Total: USD 20,000.00";
        var res = _validator.Validate(DocumentType.CommercialInvoice, shipment, text, otherShipmentsTotal: 30000m);
        Assert.True(res.IsValid);
        Assert.False(res.RequiresManualReview);
    }
}
