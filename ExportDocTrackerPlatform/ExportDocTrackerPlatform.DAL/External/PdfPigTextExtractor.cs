using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;

namespace ExportDocTrackerPlatform.DAL.External
{
    public class PdfPigTextExtractor : IPdfTextExtractor
    {
        public string ExtractNormalizedText(Func<Stream> openReadStream)
        {
            try
            {
                using var stream = openReadStream();
                using var pdf = PdfDocument.Open(stream);
                var sb = new StringBuilder();
                foreach (var page in pdf.GetPages())
                {
                    if (!string.IsNullOrWhiteSpace(page.Text))
                    {
                        sb.Append(' ').Append(page.Text);
                    }
                }

                return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
