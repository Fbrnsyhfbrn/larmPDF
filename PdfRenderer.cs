using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LarmPdf.Core;

public static class PdfRenderer
{
    public static void Render(PdfInfo info, SessionManifest manifest, IProgress<ProgressEvent> progress, SessionLogger logger, CancellationToken cancellation)
        => PdfiumRuntime.Execute(() =>
        {
            IntPtr doc = PdfiumRuntime.Open(info.SourcePath);
            try
            {
                int digits = Math.Max(3, info.PageCount.ToString().Length);
                for (int i = 0; i < info.PageCount; i++)
                {
                    cancellation.ThrowIfCancellationRequested();
                    var sourcePage = info.Pages[i];
                    var result = manifest.Pages[i];
                    if (result.RenderVerified && File.Exists(result.PngPath))
                    {
                        try { PngVerifier.Verify(result.PngPath, result.ExpectedWidthPx, result.ExpectedHeightPx, manifest.Dpi); continue; }
                        catch { result.RenderVerified = false; }
                    }
                    string target = Path.Combine(manifest.Directory, $"page-{sourcePage.Index.ToString().PadLeft(digits, '0')}.png");
                    result.PngPath = target;
                    var (w, h) = sourcePage.PixelsAt(manifest.Dpi);
                    progress.Report(new ProgressEvent("RENDER", $"Page {i + 1} / {info.PageCount} ({w}×{h})", i, info.PageCount));
                    logger.Write("RENDER", $"Page {i + 1}/{info.PageCount}; {sourcePage.WidthPt:F2}×{sourcePage.HeightPt:F2} pt; {w}×{h} px; DPI {manifest.Dpi}; rotation={sourcePage.RotationDegrees}°; box={sourcePage.BoxPolicy}");
                    try
                    {
                        RenderOne(doc, i, w, h, manifest.Dpi, target);
                        progress.Report(new ProgressEvent("VERIFY", $"Checking PNG page {i + 1}", i, info.PageCount));
                        var validation = PngVerifier.Verify(target, w, h, manifest.Dpi);
                        result.ActualWidthPx = validation.Width;
                        result.ActualHeightPx = validation.Height;
                        result.RenderVerified = true;
                        result.Error = null;
                        logger.Write("PASS", $"Page {i + 1}: {target} ({new FileInfo(target).Length} bytes); DPI {validation.DpiX:F1}/{validation.DpiY:F1}");
                    }
                    catch (Exception ex)
                    {
                        result.Error = $"RENDER/VERIFY: {ex.Message}";
                        logger.Write("FAIL", $"Page {i + 1}: {ex}");
                        // Keep good pages and stop before any Corel modification.
                        throw;
                    }
                    finally
                    {
                        OutputStore.SaveManifest(manifest);
                        progress.Report(new ProgressEvent("RENDER", $"Verified {manifest.VerifiedCount} / {info.PageCount}", i + 1, info.PageCount));
                    }
                }
            }
            finally { PdfiumNative.FPDF_CloseDocument(doc); }
            return 0;
        });

    private static void RenderOne(IntPtr document, int pageIndex, int width, int height, int dpi, string target)
    {
        IntPtr page = PdfiumNative.FPDF_LoadPage(document, pageIndex);
        if (page == IntPtr.Zero) throw new InvalidDataException($"PDFium cannot load page {pageIndex + 1}.");
        try
        {
            IntPtr bitmap = PdfiumNative.FPDFBitmap_Create(width, height, 1);
            if (bitmap == IntPtr.Zero) throw new OutOfMemoryException("PDFium cannot allocate bitmap.");
            try
            {
                // Transparent clear; PDFium paints visible page elements only.
                PdfiumNative.FPDFBitmap_FillRect(bitmap, 0, 0, width, height, 0x00000000);
                // Page /Rotate is applied by PDFium to page geometry (rotation arg = additional only).
                PdfiumNative.FPDF_RenderPageBitmap(bitmap, page, 0, 0, width, height, 0, 1);
                int stride = PdfiumNative.FPDFBitmap_GetStride(bitmap);
                IntPtr buffer = PdfiumNative.FPDFBitmap_GetBuffer(bitmap);
                if (buffer == IntPtr.Zero || stride < width * 4) throw new InvalidDataException("PDFium returned an invalid bitmap buffer.");
                int len = checked(stride * height);
                byte[] pixels = GC.AllocateUninitializedArray<byte>(len);
                Marshal.Copy(buffer, pixels, 0, len);
                BitmapSource source = BitmapSource.Create(width, height, dpi, dpi, PixelFormats.Bgra32, null, pixels, stride);
                source.Freeze();
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(source));
                string temp = target + ".partial";
                try
                {
                    using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        encoder.Save(stream);
                        stream.Flush(true);
                    }
                    // Output never contains half-written final PNG.
                    File.Move(temp, target, true);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
            finally { PdfiumNative.FPDFBitmap_Destroy(bitmap); }
        }
        finally { PdfiumNative.FPDF_ClosePage(page); }
    }
}
