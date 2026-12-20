## v0.5.2 — Stacked PNG import validation checklist

- [ ] Convert Only: exact PNG page count, no CorelDRAW document created.
- [ ] Auto Paging: a 3-page PDF results in three CorelDRAW pages (no layering regression).
- [ ] Bertumpuk: a 3-page PDF results in exactly one CorelDRAW page holding three individually selectable bitmap objects, all centered; no additional pages.
- [ ] Bertumpuk + Append: adds one new page at the end of an existing document; existing pages, shapes and dimensions remain unchanged.
- [ ] Mixed portrait/landscape: first PDF page determines stacked page dimensions, all subsequent page bitmap proportions preserved and fitted inside it.
- [ ] CMYK checkbox both ON and OFF, missing PNG/filter error paths, CorelDRAW 2026 runtime, and legacy Corel versions where supported.

Static source/ZIP validation only in packaging environment. Windows CorelDRAW build and live import are NOT TESTED here.

## v0.5.1 — Smart Vector (experimental)

Same controls as v0.5.0. The existing vector button now attempts isolated masked-image recovery after SVG normalization. Safe single-image branches are rendered with transparency at the selected DPI or higher based on embedded image pixel dimensions and queried visual bounds, cropped to alpha bounds, and embedded in the SVG at their original page coordinates and stacking position. The original SVG and transparent PNG intermediates are retained. Other vector artwork and ordinary embedded images remain unchanged. Unsupported or failed branches retain their original representation. DPI is now used for vector image recovery, not vector paths. This is not general PDF object reconstruction, background removal, or a guarantee of original resolution or visual equivalence. CorelDRAW SVG import and CMYK conversion still require target-machine visual testing. No new dependencies or controls.

# v0.5.0 validation
- Local Inkscape 1.4 test: vector-mixed.pdf page 1 separated using pdfseparate for this test only; 30 visible clone references reduced to zero; exported SVG renders at 595 x 842 pixels with exact pixel equality before/after normalization. This is not a comparison to the original PDF or a CorelDRAW test.
- Windows build, CorelDRAW SVG import, CMYK bitmap conversion, vector color conversion and color accuracy: NOT TESTED.
- Test checkbox ON/OFF, Convert Only, transparency, mixed SVG, gradients, text, append safety and large-format bitmap. Color changes depend on CorelDRAW profiles; complex fills and spot colors require inspection.

## v0.4.9 — SVG vector route

Uses installed Inkscape x64 (1.4 tested on Linux) with Poppler PDF import, plain SVG and text-to-path. INSTALL.bat offers optional dependency installation through WinGet; VECTOR-REQUIREMENTS.bat installs it separately. Manual: https://inkscape.org/release/ (default install directory). SVG files retained for manual Ctrl+I. No silent PNG fallback. Windows build and Corel SVG import not tested. Prior notes below describe earlier releases.

# Validation
- PASS: byte-for-byte renderer source and native startup preservation against Setup Edition.
- PASS: static inspection of version gate removal and target metadata checks.
- NOT TESTED: PowerShell execution, prerequisite installation, Windows compilation, deployment, older-version Docker loading/import.
- v0.4.5 reported working by user on CorelDRAW 2026. No version-specific runtime certification for v0.4.6.

## v0.4.7
- Static inspection: isolated vector command and UI action; PNG Run method and PDF rendering implementation unchanged.
- NOT TESTED: Windows compilation, native PDF opening, filter dialogs, object traversal, visual fidelity, multi-page vector import and older versions.
- Suggested fixtures: single-a4.pdf, mixed-portrait-landscape.pdf, transparent-art.pdf, rotated-90.pdf and vector-mixed.pdf. Compare page count, dimensions and artwork visually. Test cancel, corrupted PDF, scanned PDF and PNG regression.
- PASS (local): vector-mixed.pdf inspected using PyMuPDF: two pages (595 × 842 and 842 × 595 pt), two vector paths, one raster image and extractable text on page 1. This tests the fixture, not the CorelDRAW import.
- PASS (local): byte comparison of all Core/*.cs, startup.cpp and the original PNG Run method against v0.4.6.

## v0.4.8
- User log: v0.4.7 PDF inspection passed; OpenDocument failed with 0x80004005.
- Static checks: original PNG Run method, existing PDFium renderer files, startup and installer unchanged; ZIP integrity checked.
- NOT TESTED: Windows compilation, PDFium page extraction ABI on Windows, vector ImportEx, actual object placement, filter cancellation, multi-page mapping.

Inkscape isolated export: RGBA (417, 417); alpha crop (126, 126); unrelated rectangle excluded. Reference Python crop/reinsert comparison at 300 DPI: mean absolute channel delta 0.0000; max 0. C# implementation and CorelDRAW runtime NOT TESTED.
PNG Run method, PDFium core files, startup and installer verified byte-identical (Run method text-identical).
