using System.Text;
using System.Text.RegularExpressions;
using PDFtoImage;
using Tesseract;

namespace ExportDocTrackerPlatform.DAL.External
{
    /// <summary>
    /// Fast PdfPig text extraction with free open-source OCR fallback (PDFtoImage + Tesseract)
    /// for image-only scanned PDFs. Returns empty string on failure so caller flags NeedsReview.
    /// </summary>
    public class PdfOcrFallbackTextExtractor : IPdfTextExtractor
    {
        private const int MaxOcrPages = 3;
        private const int MinReadableAlnum = 20;
        private readonly PdfPigTextExtractor _pdfPig = new();

        public string ExtractNormalizedText(Func<Stream> openReadStream)
        {
            var digitalText = _pdfPig.ExtractNormalizedText(openReadStream);
            if (digitalText.Count(char.IsLetterOrDigit) >= MinReadableAlnum)
            {
                return digitalText;
            }

            var ocrText = TryExtractWithOcr(openReadStream);
            return ocrText.Count(char.IsLetterOrDigit) >= MinReadableAlnum
                ? ocrText
                : digitalText;
        }

        public static string TryExtractWithOcr(Func<Stream> openReadStream)
        {
            if (!(OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()))
            {
                return string.Empty;
            }

            var tessdataPath = ResolveTessdataPath();
            if (tessdataPath == null)
            {
                return string.Empty;
            }

            try
            {
                byte[] pdfBytes;
                using (var stream = openReadStream())
                using (var ms = new MemoryStream())
                {
                    stream.CopyTo(ms);
                    pdfBytes = ms.ToArray();
                }

                if (pdfBytes.Length == 0)
                {
                    return string.Empty;
                }

                var pageCount = Math.Min(MaxOcrPages, Conversion.GetPageCount(pdfBytes));
                if (pageCount <= 0)
                {
                    return string.Empty;
                }

                using var engine = new TesseractEngine(tessdataPath, "eng", EngineMode.Default);
                var sb = new StringBuilder();

                for (var i = 0; i < pageCount; i++)
                {
                    using var pngStream = new MemoryStream();
                    Conversion.SavePng(pngStream, pdfBytes, page: i, options: new RenderOptions(Dpi: 200));
                    var pngBytes = pngStream.ToArray();
                    if (pngBytes.Length == 0)
                    {
                        continue;
                    }

                    using var img = Pix.LoadFromMemory(pngBytes);
                    using var page = engine.Process(img);
                    var text = page.GetText();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        sb.Append(' ').Append(text);
                    }
                }

                return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
            }
            catch
            {
                // Graceful fallback: missing native library or unreadable image keeps NeedsReview behavior.
                return string.Empty;
            }
        }

        private static string? ResolveTessdataPath()
        {
            var candidates = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "tessdata"),
                Path.Combine(Directory.GetCurrentDirectory(), "tessdata")
            };

            foreach (var dir in candidates)
            {
                if (Directory.Exists(dir) && File.Exists(Path.Combine(dir, "eng.traineddata")))
                {
                    return dir;
                }
            }

            return null;
        }
    }
}
