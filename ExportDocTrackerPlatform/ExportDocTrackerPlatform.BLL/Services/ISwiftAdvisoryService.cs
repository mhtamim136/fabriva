namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface ISwiftAdvisoryService
    {
        bool IsValidBicFormat(string? bic);
        string NormalizeBic(string bic);
        string VerificationModeLabel { get; }
    }
}
