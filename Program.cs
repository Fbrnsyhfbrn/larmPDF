using System.Globalization;
using System.Text;
using LarmPdf.Core;
internal static class Program
{
    private sealed class InlineProgress : IProgress<ProgressEvent>
    {
        private readonly SessionLogger log;
        public InlineProgress(SessionLogger log) => this.log = log;
        public void Report(ProgressEvent value) => log.Write(value.Level, value.Message);
    }
    private static int InspectVector(string source, string handoff)
    {
        try
        {
            string folder = OutputStore.CreateSessionDirectory(OutputStore.DefaultOutput);
            string snapshot = Path.Combine(folder, "source.pdf");
            File.Copy(source, snapshot, false);
            var info = PdfAnalyzer.Analyze(snapshot);
            var lines = new List<string> { "OK", folder, info.PageCount.ToString(CultureInfo.InvariantCulture), snapshot };
            var pageFiles = VectorPageSplitter.Split(snapshot, folder, info);
            foreach (var p in info.Pages) lines.Add(FormattableString.Invariant($"{p.WidthPt:R}\t{p.HeightPt:R}\t{pageFiles[p.Index-1]}"));
            File.WriteAllLines(handoff, lines, Encoding.Unicode);
            return 0;
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(handoff, "ERROR\r\n" + ex, Encoding.Unicode); } catch { }
            return 1;
        }
    }
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "--vector-inspect") return InspectVector(args[1], args[2]);
        if (args.Length != 3 && (args.Length != 4 || args[3] != "--large")) return 2;
        string handoff = args[2];
        SessionManifest? manifest = null;
        try
        {
            int dpi = int.Parse(args[1], CultureInfo.InvariantCulture);
            var info = PdfAnalyzer.Analyze(args[0]);
            long worst = DpiGuards.Validate(info.Pages, dpi);
            manifest = new SessionManifest { SourcePdf = info.SourcePath, Directory = OutputStore.CreateSessionDirectory(OutputStore.DefaultOutput), Dpi = dpi, Target = "CorelDRAW native Docker handoff" };
            using var log = new SessionLogger(manifest.SessionId);
            try { log.Write("RAM", MemoryGuard.Advisory(worst)); } catch (Exception ex) { log.Write("WARN", "RAM advisory unavailable: " + ex.Message); }
            foreach (var p in info.Pages)
            {
                var (w,h) = p.PixelsAt(dpi);
                manifest.Pages.Add(new PageResult { PdfPage=p.Index, WidthPt=p.WidthPt, HeightPt=p.HeightPt, RotationDegrees=p.RotationDegrees, BoxPolicy=p.BoxPolicy, ExpectedWidthPx=w, ExpectedHeightPx=h });
            }
            OutputStore.SaveManifest(manifest);
            PdfRenderer.Render(info, manifest, new InlineProgress(log), log, CancellationToken.None);
            if (manifest.VerifiedCount != info.PageCount) throw new InvalidDataException("Incomplete render");
            manifest.Result="RENDER_VERIFIED_IMPORT_PENDING";
            manifest.FinishedAt=DateTimeOffset.Now;
            OutputStore.SaveManifest(manifest);
            var lines = new List<string> { "OK", manifest.Directory, info.PageCount.ToString(CultureInfo.InvariantCulture) };
            foreach(var p in manifest.Pages) lines.Add(FormattableString.Invariant($"{p.WidthPt:R}\t{p.HeightPt:R}\t{p.PngPath}"));
            File.WriteAllLines(handoff, lines, Encoding.Unicode);
            return 0;
        }
        catch(Exception ex)
        {
            if (manifest != null) { manifest.Result="FAILED"; manifest.Error=ex.ToString(); manifest.FinishedAt=DateTimeOffset.Now; try { OutputStore.SaveManifest(manifest); } catch {} }
            try { File.WriteAllText(handoff, "ERROR\r\n"+ex, Encoding.Unicode); } catch {}
            return 1;
        }
    }
}
