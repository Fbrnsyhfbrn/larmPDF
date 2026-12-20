using System.Runtime.InteropServices;

namespace LarmPdf.Core;

internal static class PdfiumNative
{
    private const string Library = "pdfium.dll";
    // PDFium's Windows FPDF_CALLCONV is __stdcall (Winapi).
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern void FPDF_InitLibrary();
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern void FPDF_DestroyLibrary();
    [DllImport(Library, CallingConvention = CallingConvention.Winapi, CharSet = CharSet.Ansi)]
    internal static extern IntPtr FPDF_LoadDocument([MarshalAs(UnmanagedType.LPUTF8Str)] string filePath, IntPtr password);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern uint FPDF_GetLastError();
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern int FPDF_GetPageCount(IntPtr document);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern IntPtr FPDF_LoadPage(IntPtr document, int pageIndex);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern float FPDF_GetPageWidthF(IntPtr page);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern float FPDF_GetPageHeightF(IntPtr page);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern int FPDFPage_GetRotation(IntPtr page);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern void FPDF_ClosePage(IntPtr page);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern void FPDF_CloseDocument(IntPtr document);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern IntPtr FPDFBitmap_Create(int width, int height, int alpha);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern void FPDFBitmap_Destroy(IntPtr bitmap);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern IntPtr FPDFBitmap_GetBuffer(IntPtr bitmap);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern int FPDFBitmap_GetStride(IntPtr bitmap);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)] internal static extern void FPDFBitmap_FillRect(IntPtr bitmap, int left, int top, int width, int height, uint color);
    [DllImport(Library, CallingConvention = CallingConvention.Winapi)]
    internal static extern void FPDF_RenderPageBitmap(IntPtr bitmap, IntPtr page, int left, int top, int width, int height, int rotation, int flags);

    internal static string LastErrorMessage()
    {
        uint n = FPDF_GetLastError();
        return n switch
        {
            0 => "PDFium returned no error code",
            1 => "Unknown PDFium error",
            2 => "File is missing or cannot be opened",
            3 => "Invalid PDF format or corrupted document",
            4 => "Password is required or incorrect",
            5 => "Unsupported security scheme",
            6 => "Page not found or corrupted content",
            _ => $"PDFium error {n}"
        };
    }
}

/// <summary>PDFium calls are serialized; initialized once for the process lifetime.</summary>
internal static class PdfiumRuntime
{
    private static readonly object Sync = new();
    private static bool _initialized;
    internal static T Execute<T>(Func<T> action)
    {
        lock (Sync)
        {
            if (!_initialized)
            {
                PdfiumNative.FPDF_InitLibrary();
                _initialized = true;
                AppDomain.CurrentDomain.ProcessExit += (_, _) =>
                {
                    lock (Sync)
                    {
                        if (_initialized) PdfiumNative.FPDF_DestroyLibrary();
                        _initialized = false;
                    }
                };
            }
            return action();
        }
    }

    internal static IntPtr Open(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("PDF not found", path);
        var doc = PdfiumNative.FPDF_LoadDocument(path, IntPtr.Zero);
        if (doc == IntPtr.Zero) throw new InvalidDataException(PdfiumNative.LastErrorMessage());
        return doc;
    }
}
