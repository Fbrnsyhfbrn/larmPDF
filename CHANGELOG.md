## v0.5.3 — Active Canvas revision

- Replace Bertumpuk with Convert as Canvas: import into the existing active page/layer, no new page or document, preserve canvas size and existing objects. Original PDF dimensions retained proportionally.

## v0.5.3 — Compact Converter

- Rename section to Converter.
- Place Auto Paging and Bertumpuk import buttons side by side in equal-width columns; move explanatory text into tooltips.
- Keep Convert Only and all import behavior unchanged.

## v0.5.2 — Convert + Import: Auto Paging / Bertumpuk

- Docker offers two distinct Convert + Import actions: Auto Paging (one CorelDRAW page for each PDF page) and Bertumpuk/Stacked (all rendered PDF pages as independent bitmap objects on ONE CorelDRAW page).
- Stacked mode uses the first PDF page size as its single CorelDRAW canvas, proportionally fits each imported bitmap inside it, and centers all objects at exactly the same point. Import order is preserved as separate editable/selectable bitmap objects (not merged into one bitmap).
- When Append to active document is checked, stacked mode adds only ONE new page at the end; existing pages and their objects are left untouched. Auto Paging retains its original behavior. Convert Only and experimental SVG/vector import are unchanged.
- Each inserted bitmap is validated and labeled in the CorelDRAW object manager as larmPDF.Stack.Page.0001 etc. Per-page logs record the layout and imported object count. PNG output is retained.
- Windows CorelDRAW runtime compilation/import requires target-machine testing.

## v0.5.1 — Smart Vector (experimental)

Same controls as v0.5.0. The existing vector button now attempts isolated masked-image recovery after SVG normalization. Safe single-image branches are rendered with transparency at the selected DPI or higher based on embedded image pixel dimensions and queried visual bounds, cropped to alpha bounds, and embedded in the SVG at their original page coordinates and stacking position. The original SVG and transparent PNG intermediates are retained. Other vector artwork and ordinary embedded images remain unchanged. Unsupported or failed branches retain their original representation. DPI is now used for vector image recovery, not vector paths. This is not general PDF object reconstruction, background removal, or a guarantee of original resolution or visual equivalence. CorelDRAW SVG import and CMYK conversion still require target-machine visual testing. No new dependencies or controls.

# v0.5.0
- Add one Auto CMYK checkbox (default on, session-only).
- Verify imported bitmap CMYK mode and supported vector colors; report partial conversion warnings.
- Normalize SVG clones into independent paths; retain raw SVG and logs, verify unchanged geometry, use explicit SVG filter.
- No changes to PDFium renderer, native startup or installer.

## v0.4.9 — SVG vector route

Uses installed Inkscape x64 (1.4 tested on Linux) with Poppler PDF import, plain SVG and text-to-path. INSTALL.bat offers optional dependency installation through WinGet; VECTOR-REQUIREMENTS.bat installs it separately. Manual: https://inkscape.org/release/ (default install directory). SVG files retained for manual Ctrl+I. No silent PNG fallback. Windows build and Corel SVG import not tested. Prior notes below describe earlier releases.

## v0.4.8 — Vector Import Fix
- Replaced failing native OpenDocument with typed Layer.ImportEx(cdrPDF).
- Added PDFium vector-preserving page extraction and geometry checks.
- New document only; partial results retained. No PNG changes.
- Windows vector execution remains untested.

## v0.4.7 — Experimental Vector Edition
- Add isolated native PDF open mode with PDFium metadata-only preflight, source snapshot and page/object diagnostics.
- Preserve PNG flow, installer automation, startup host and renderer implementation.
- No raster tracing or automatic fallback. Windows runtime not tested.

## v0.4.6 — Universal Compatibility Edition
- Discover x64 CorelDRAW versions without a fixed major-version gate.
- Check/install requirements once; compile and deploy per detected target.
- Bind cached payloads to target path, version and SDK hashes.
- Multi-version diagnostics and uninstall discovery.
- Preserve v0.4.5 rendering worker, DPI and startup behavior.
- Windows multi-version installation and runtime not yet tested.

# v0.4.5

- Remove policy-based memory caps and blocking physical RAM check.
- Remove Large PDF toggle; preserve requested DPI.
- Preserve technical buffer checks, error handling and typed Corel import.
- Add geometry tests above former limits (not executed here).

# v0.4.4
- Eliminate dynamic Corel document, page and shape dispatch in the import path; compare numeric bitmap shape types explicitly.
- Log verified bitmap type and dimensions; warn about partial documents on failure.
- Add confirmed large PDF mode, with physical RAM preflight above 1024 MiB; keep default limit and DPI unchanged.
- Keep native startup, GUID, installer and JXL isolation unchanged.
- Windows build and full import verification pending.

# v0.4.3 — Typed PNG import fix

- Replace dynamic ImportEx invocation with early-bound VGCore.Layer.ImportEx(string, cdrPNG), matching the JXL baseline.
- Log PNG path, object counts and full exception; clear stale session folder.
- Native startup, GUID, rendering engine and deployment unchanged.
- Windows compilation and Corel import not yet tested.

# v0.4.2
- Preserve legacy/unrecognized larmPDF directory after explicit consent.
- Stage runtime outside Addons, verify required files, activate and restore backup on failure.
- Reuse previous build. Windows deployment/startup not tested here.

## v0.4.1
- Deployment transcripts and visible elevated errors.
- Retry previously built payload without recompiling.
- Native host and PDF engine unchanged. Windows execution not tested.

# 0.4.0
- Native CPG startup adapted from supplied JXL baseline.
- Matching XSLT registrations and isolated identities.
- Installer builds worker and smoke-tests mixed PDF.
- Drag/drop, DPI, separate convert/import, local logs.
- Windows validation pending.

## v0.4.5 Setup Edition
- Add opt-in prerequisite installation and check-only mode, C++/SDK compile probe, expanded README and manual guide.
- Preserve v0.4.5 runtime source unchanged. Windows setup not yet tested.

### v0.5.3 Canvas import repair
- Activate the existing page and visible editable artwork layer before PNG import. Use COM identity for document/page guards and StaticID for new bitmap detection. Select the imported bitmap; log target page and layer. No new document/page. Windows runtime validation pending.


### v0.5.3 — Live canvas import fix
Convert as Canvas resolves the current page and its artwork layer after rendering, rather than comparing page COM wrappers. Switching pages within the same document during rendering targets the page active at completion. Switching documents aborts safely and retains PNGs. No new page or document is created. Windows/CorelDRAW runtime validation is still required.
