using System.Text.Json;
namespace LarmPdf.Core;

public sealed class OutputStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    public static string AppDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "larmPDF");
    public static string DefaultOutput => Path.Combine(AppDirectory, "output");
    public static string Logs => Path.Combine(AppDirectory, "logs");

    public static string CreateSessionDirectory(string outputRoot)
    {
        Directory.CreateDirectory(outputRoot);
        for (int i = 0; i < 100; i++)
        {
            string suffix = Guid.NewGuid().ToString("N")[..8];
            string name = $"session-{DateTime.Now:yyyyMMdd-HHmmss}-{suffix}";
            string path = Path.Combine(outputRoot, name);
            if (!Directory.Exists(path)) { Directory.CreateDirectory(path); return path; }
        }
        throw new IOException("Unable to allocate unique output directory.");
    }

    public static void SaveManifest(SessionManifest manifest)
    {
        string path = Path.Combine(manifest.Directory, "manifest.json");
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(manifest, JsonOptions));
        File.Move(tmp, path, true);
    }

}
