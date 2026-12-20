namespace LarmPdf.Core;

public static class DpiGuards
{
    public const long WarningRawBytes = 256L * 1024L * 1024L;

    public static (int Width, int Height) Pixels(double widthPt, double heightPt, int dpi)
    {
        if (dpi < 1) throw new ArgumentOutOfRangeException(nameof(dpi), "DPI must be a positive integer.");
        if (!double.IsFinite(widthPt) || !double.IsFinite(heightPt) || widthPt <= 0 || heightPt <= 0)
            throw new ArgumentException("PDF page dimensions must be positive finite values.");
        double w = Math.Ceiling(widthPt * dpi / 72d);
        double h = Math.Ceiling(heightPt * dpi / 72d);
        if (!double.IsFinite(w) || !double.IsFinite(h) || w > int.MaxValue / 4 || h > int.MaxValue / 4)
            throw new InvalidOperationException("Pixel dimensions exceed the rendering engine limit.");
        return ((int)w, (int)h);
    }

    public static long Bytes(int width, int height) => checked((long)width * height * 4);

    public static long Validate(IReadOnlyList<PdfPageInfo> pages, int dpi)
    {
        if (pages.Count == 0) throw new InvalidDataException("PDF contains no pages.");
        long worst = 0;
        foreach (var page in pages)
        {
            var (w, h) = Pixels(page.WidthPt, page.HeightPt, dpi);
            long bytes = Bytes(w, h);
            // Marshal.Copy / WPF encoder use Int32-length buffers; fail before native allocation.
            if (bytes > int.MaxValue)
                throw new InvalidOperationException($"Page {page.Index} exceeds the .NET encoder single-array limit (~2 GiB). Lower DPI or split the source page.");
            worst = Math.Max(worst, bytes);
        }
        return worst;
    }
}
