using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using PDFtoImage;
using Tesseract;

namespace ExportDocTrackerPlatform.DAL.External
{
    /// <summary>
    /// Fast PdfPig text extraction with free open-source OCR fallback (PDFtoImage + Tesseract)
    /// for image-only scanned PDFs. Uses bundled Tesseract NuGet binaries on Windows and
    /// automatically falls back to the system `tesseract` CLI on Linux/Docker.
    /// Returns empty string on failure so caller flags NeedsReview.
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

                var renderedPages = new List<byte[]>(pageCount);
                for (var i = 0; i < pageCount; i++)
                {
                    using var pngStream = new MemoryStream();
                    Conversion.SavePng(pngStream, pdfBytes, page: i, options: new RenderOptions(Dpi: 200));
                    var pngBytes = pngStream.ToArray();
                    if (pngBytes.Length > 0)
                    {
                        renderedPages.Add(pngBytes);
                    }
                }

                if (renderedPages.Count == 0)
                {
                    return string.Empty;
                }

                var extracted = TryRunTesseractNuGet(renderedPages, tessdataPath);
                if (string.IsNullOrWhiteSpace(extracted))
                {
                    extracted = TryRunTesseractCli(renderedPages, tessdataPath);
                }

                return Regex.Replace(extracted, @"\s+", " ").Trim();
            }
            catch
            {
                // Graceful fallback: missing native library or unreadable image keeps NeedsReview behavior.
                return string.Empty;
            }
        }

        private static string TryRunTesseractNuGet(List<byte[]> renderedPages, string tessdataPath)
        {
            try
            {
                using var engine = new TesseractEngine(tessdataPath, "eng", EngineMode.Default);
                var sb = new StringBuilder();
                foreach (var pngBytes in renderedPages)
                {
                    using var img = Pix.LoadFromMemory(pngBytes);
                    using var page = engine.Process(img);
                    var text = page.GetText();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        sb.Append(' ').Append(text);
                    }
                }

                return sb.ToString();
            }
            catch
            {
                // Expected on Linux when Tesseract 5.2.0 NuGet lacks matching .so binaries.
                return string.Empty;
            }
        }

        private static string TryRunTesseractCli(List<byte[]> renderedPages, string tessdataPath)
        {
            var sb = new StringBuilder();
            foreach (var pngBytes in renderedPages)
            {
                var tempPng = Path.Combine(Path.GetTempPath(), $"fabriva_ocr_{Guid.NewGuid():N}.png");
                try
                {
                    File.WriteAllBytes(tempPng, pngBytes);
                    var psi = new ProcessStartInfo("tesseract")
                    {
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    psi.ArgumentList.Add(tempPng);
                    psi.ArgumentList.Add("stdout");
                    psi.ArgumentList.Add("--tessdata-dir");
                    psi.ArgumentList.Add(tessdataPath);
                    psi.ArgumentList.Add("-l");
                    psi.ArgumentList.Add("eng");

                    using var process = Process.Start(psi);
                    if (process == null)
                    {
                        return string.Empty;
                    }

                    var outputTask = process.StandardOutput.ReadToEndAsync();
                    var errorTask = process.StandardError.ReadToEndAsync();
                    if (!process.WaitForExit(15000))
                    {
                        try { process.Kill(entireProcessTree: true); } catch { }
                        return string.Empty;
                    }

                    var output = outputTask.GetAwaiter().GetResult();
                    _ = errorTask.GetAwaiter().GetResult();
                    if (process.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
                    {
                        sb.Append(' ').Append(output);
                    }
                }
                catch
                {
                    return string.Empty;
                }
                finally
                {
                    try
                    {
                        if (File.Exists(tempPng))
                        {
                            File.Delete(tempPng);
                        }
                    }
                    catch
                    {
                    }
                }
            }

            return sb.ToString();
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
