namespace ExportDocTrackerPlatform.DAL.External
{
    public interface IPdfTextExtractor
    {
        string ExtractNormalizedText(Func<Stream> openReadStream);
    }
}
