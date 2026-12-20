using System.Text.Json.Serialization;

namespace LarmPdf.Core;

public sealed record PdfPageInfo(int Index, double WidthPt, double HeightPt, int RotationDegrees, string BoxPolicy)
{
    public double WidthMm => WidthPt * 25.4 / 72.0;
    public double HeightMm => HeightPt * 25.4 / 72.0;
    public (int Width, int Height) PixelsAt(int dpi) => DpiGuards.Pixels(WidthPt, HeightPt, dpi);
}

public sealed record PdfInfo(string SourcePath, long FileSize, IReadOnlyList<PdfPageInfo> Pages)
{
    public int PageCount => Pages.Count;
}

public sealed class PageResult
{
    public int PdfPage { get; set; }
    public double WidthPt { get; set; }
    public double HeightPt { get; set; }
    public int RotationDegrees { get; set; }
    public string BoxPolicy { get; set; } = "PDFium displayable page area";
    public int ExpectedWidthPx { get; set; }
    public int ExpectedHeightPx { get; set; }
    public int? ActualWidthPx { get; set; }
    public int? ActualHeightPx { get; set; }
    public string PngPath { get; set; } = "";
    public bool RenderVerified { get; set; }
    public int? CorelPage { get; set; }
    public bool ImportedVerified { get; set; }
    public string? Error { get; set; }
}

public sealed class SessionManifest
{
    public string SessionId { get; set; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.Now;
    public DateTimeOffset? FinishedAt { get; set; }
    public string SourcePdf { get; set; } = "";
    public string Directory { get; set; } = "";
    public int Dpi { get; set; }
    public string Engine { get; set; } = "PDFium (bblanchon.PDFium.Win32 158.0.8111)";
    public string Target { get; set; } = "Convert Only";
    public string Result { get; set; } = "IN_PROGRESS";
    public string? CorelVersion { get; set; }
    public string? CorelDocumentMode { get; set; }
    public string? Error { get; set; }
    public List<PageResult> Pages { get; set; } = new();
    [JsonIgnore] public int VerifiedCount => Pages.Count(x => x.RenderVerified);
    [JsonIgnore] public int ImportedCount => Pages.Count(x => x.ImportedVerified);
}

public sealed record ProgressEvent(string Level, string Message, int Completed, int Total)
{
    public double Percent => Total == 0 ? 0 : 100.0 * Completed / Total;
}

public sealed record CorelImportOptions(bool AppendToActive, bool LaunchIfMissing);
public sealed record CorelImportResult(string Version, string Mode, int PagesImported);
