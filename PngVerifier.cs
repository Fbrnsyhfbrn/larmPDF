using System.Windows.Media.Imaging;

namespace LarmPdf.Core;

public static class PngVerifier
{
    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];
    public static (int Width, int Height, double DpiX, double DpiY) Verify(string path, int expectedWidth, int expectedHeight, int expectedDpi)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length < 40) throw new InvalidDataException("PNG missing/too small.");
        Span<byte> signature = stackalloc byte[8];
        file.ReadExactly(signature);
        if (!signature.SequenceEqual(Signature)) throw new InvalidDataException("Invalid PNG signature.");
        file.Position = 0;
        var decoder = new PngBitmapDecoder(file, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        if (decoder.Frames.Count != 1) throw new InvalidDataException("Expected one PNG frame.");
        var frame = decoder.Frames[0];
        if (frame.PixelWidth != expectedWidth || frame.PixelHeight != expectedHeight)
            throw new InvalidDataException($"PNG size {frame.PixelWidth}×{frame.PixelHeight}, expected {expectedWidth}×{expectedHeight}.");
        // WIC rounds pHYs physical resolution to integers pixels per meter (~0.02 DPI).
        if (Math.Abs(frame.DpiX - expectedDpi) > 1 || Math.Abs(frame.DpiY - expectedDpi) > 1)
            throw new InvalidDataException($"PNG DPI metadata {frame.DpiX:F1}×{frame.DpiY:F1}, expected {expectedDpi}.");
        return (frame.PixelWidth, frame.PixelHeight, frame.DpiX, frame.DpiY);
    }
}
