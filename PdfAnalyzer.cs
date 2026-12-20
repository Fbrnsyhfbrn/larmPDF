namespace LarmPdf.Core;

public static class PdfAnalyzer
{
    public static PdfInfo Analyze(string path) => PdfiumRuntime.Execute(() =>
    {
        string fullPath = Path.GetFullPath(path);
        var fi = new FileInfo(fullPath);
        if (!fi.Exists || fi.Length == 0) throw new InvalidDataException("PDF file is missing or empty.");
        IntPtr doc = PdfiumRuntime.Open(fullPath);
        try
        {
            int count = PdfiumNative.FPDF_GetPageCount(doc);
            if (count <= 0) throw new InvalidDataException("PDF has no readable pages.");
            var pages = new List<PdfPageInfo>(count);
            for (int i = 0; i < count; i++)
            {
                IntPtr page = PdfiumNative.FPDF_LoadPage(doc, i);
                if (page == IntPtr.Zero) throw new InvalidDataException($"Unable to read PDF page {i + 1}.");
                try
                {
                    double w = PdfiumNative.FPDF_GetPageWidthF(page);
                    double h = PdfiumNative.FPDF_GetPageHeightF(page);
                    if (!double.IsFinite(w) || !double.IsFinite(h) || w <= 0 || h <= 0)
                        throw new InvalidDataException($"Invalid dimensions for page {i + 1}.");
                    // Page dimensions already incorporate PDF /Rotate.
                    int rotation = PdfiumNative.FPDFPage_GetRotation(page);
                    if (rotation < 0 || rotation > 3) throw new InvalidDataException($"Invalid rotation on page {i + 1}.");
                    pages.Add(new PdfPageInfo(i + 1, w, h, rotation * 90, "PDFium effective display area (CropBox / MediaBox intersection)"));
                }
                finally { PdfiumNative.FPDF_ClosePage(page); }
            }
            return new PdfInfo(fullPath, fi.Length, pages);
        }
        finally { PdfiumNative.FPDF_CloseDocument(doc); }
    });
}
