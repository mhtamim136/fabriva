using ExportDocTrackerPlatform.BLL.Services;

namespace ExportDocTrackerPlatform.Tests;

public class CanonicalJsonHasherTests
{
    [Fact]
    public void HashObject_ProducesIdenticalHashRegardlessOfKeyOrder()
    {
        var first = CanonicalJsonHasher.HashObject(new Dictionary<string, object?>
        {
            ["lcNumber"] = "LC-2027-001",
            ["lcAmount"] = "50000.00",
            ["currency"] = "USD"
        });

        var second = CanonicalJsonHasher.HashObject(new Dictionary<string, object?>
        {
            ["currency"] = "USD",
            ["lcAmount"] = "50000.00",
            ["lcNumber"] = "LC-2027-001"
        });

        Assert.Equal(first.CanonicalJson, second.CanonicalJson);
        Assert.Equal(first.Sha256Hex, second.Sha256Hex);
        Assert.Equal(64, first.Sha256Hex.Length);
    }
}
