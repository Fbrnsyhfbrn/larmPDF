using LarmPdf.Core;

int passed = 0;
void Test(string title, Action action)
{
    try { action(); Console.WriteLine("PASS " + title); passed++; }
    catch { Console.Error.WriteLine("FAIL " + title); throw; }
}
void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"Expected {expected}, got {actual}");
}
void Throws<T>(Action run) where T : Exception
{
    try { run(); }
    catch (T) { return; }
    throw new Exception("Expected " + typeof(T).Name);
}

Test("US Letter at 300 DPI", () =>
{
    var (w, h) = DpiGuards.Pixels(612, 792, 300);
    Equal(2550, w); Equal(3300, h);
});
Test("DPI changes pixels, not physical dimensions", () =>
{
    var p = new PdfPageInfo(1, 612, 792, 0, "test");
    var (w1, h1) = p.PixelsAt(150);
    var (w2, h2) = p.PixelsAt(300);
    Equal(w1 * 2, w2); Equal(h1 * 2, h2);
    Equal(612.0, p.WidthPt);
});
Test("Landscape rotation dimension is preserved", () =>
{
    var p = new PdfPageInfo(1, 792, 612, 90, "test");
    Equal((3300, 2550), p.PixelsAt(300));
});
Test("Reject invalid DPI", () =>
{
    Throws<ArgumentOutOfRangeException>(() => DpiGuards.Pixels(612, 792, 0));
    Throws<ArgumentOutOfRangeException>(() => DpiGuards.Pixels(612, 792, -8));
});
Test("Reject bitmap beyond encoder buffer limit", () =>
{
    var pages = new[] { new PdfPageInfo(1, 10000, 9000, 0, "test") };
    Throws<InvalidOperationException>(() => DpiGuards.Validate(pages, 300));
});
Test("Detect enormous pixel dimensions / overflow", () =>
{
    Throws<InvalidOperationException>(() => DpiGuards.Pixels(100000000, 100000000, 600));
});
Test("Mixed page dimension validation", () =>
{
    var pages = new [] { new PdfPageInfo(1, 612, 792, 0, "test"), new PdfPageInfo(2, 792, 612, 90, "test") };
    long bytes = DpiGuards.Validate(pages, 150);
    Equal((long)1275 * 1650 * 4, bytes);
});
Test("Admit 1064 MiB geometry without artificial limit", () =>
{
    var pages = new[] { new PdfPageInfo(1, 4008, 4008, 0, "test") };
    long bytes = DpiGuards.Validate(pages, 300);
    Equal(1115560000L, bytes);
});
Test("Admit 1600 MiB geometry without artificial limit", () =>
{
    var pages = new[] { new PdfPageInfo(1, 4800, 5040, 0, "test") };
    Equal(1680000000L, DpiGuards.Validate(pages, 300));
});
Console.WriteLine($"{passed} / {passed} deterministic unit checks passed.");
