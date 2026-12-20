using System.Runtime.InteropServices;
using System.Globalization;
namespace LarmPdf.Core;

internal static class VectorPageSplitter
{
    [DllImport("pdfium.dll", CallingConvention=CallingConvention.Winapi)]
    private static extern IntPtr FPDF_CreateNewDocument();
    [DllImport("pdfium.dll", CallingConvention=CallingConvention.Winapi)]
    private static extern int FPDF_ImportPages(IntPtr dest, IntPtr src, [MarshalAs(UnmanagedType.LPStr)] string pages, int index);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int WriteBlock(IntPtr self, IntPtr data, uint size);
    [StructLayout(LayoutKind.Sequential)]
    private struct FileWrite { public int version; public IntPtr writeBlock; }
    [DllImport("pdfium.dll", CallingConvention=CallingConvention.Winapi)]
    private static extern int FPDF_SaveAsCopy(IntPtr doc, ref FileWrite writer, uint flags);

    internal static string[] Split(string source, string folder, PdfInfo info) => PdfiumRuntime.Execute(() =>
    {
        if (info.PageCount == 1) return new[] { source };
        var result = new string[info.PageCount];
        IntPtr src = PdfiumRuntime.Open(source);
        try {
            for (int i=0; i<result.Length; i++) {
                string destPath = Path.Combine(folder, $"vector-page-{i+1:D4}.pdf");
                IntPtr dest = FPDF_CreateNewDocument();
                if (dest == IntPtr.Zero) throw new IOException("PDFium could not create page document.");
                try {
                    if (FPDF_ImportPages(dest, src, (i+1).ToString(CultureInfo.InvariantCulture), 0)==0)
                        throw new IOException($"PDFium page extraction failed: {i+1}");
                    using (var stream = new FileStream(destPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                        Exception? failure = null;
                        byte[] buffer = new byte[65536];
                        WriteBlock callback = (_, data, size) => {
                            try {
                                if (size > int.MaxValue) throw new IOException("PDFium write block too large.");
                                int remaining=(int)size, offset=0;
                                while (remaining>0) {
                                    int n=Math.Min(buffer.Length,remaining);
                                    Marshal.Copy(IntPtr.Add(data,offset),buffer,0,n);
                                    stream.Write(buffer,0,n); remaining-=n; offset+=n;
                                }
                                return 1;
                            } catch(Exception ex) { failure=ex; return 0; }
                        };
                        var writer = new FileWrite { version=1, writeBlock=Marshal.GetFunctionPointerForDelegate(callback) };
                        int ok=FPDF_SaveAsCopy(dest, ref writer, 0);
                        GC.KeepAlive(callback);
                        if (ok==0 || failure!=null) throw new IOException("PDFium save failed for page "+(i+1),failure);
                    }
                } finally { PdfiumNative.FPDF_CloseDocument(dest); }
                var check=PdfAnalyzer.Analyze(destPath);
                var expected=info.Pages[i];
                if(check.PageCount!=1 || Math.Abs(check.Pages[0].WidthPt-expected.WidthPt)>.5 || Math.Abs(check.Pages[0].HeightPt-expected.HeightPt)>.5 || check.Pages[0].RotationDegrees!=expected.RotationDegrees)
                    throw new IOException("Extracted page geometry mismatch: "+(i+1));
                result[i]=destPath;
            }
            return result;
        } finally { PdfiumNative.FPDF_CloseDocument(src); }
    });
}
