# EverythingPal

**English** · [简体中文](README.zh-CN.md)

Search local files and folders with Everything from PowerToys Command Palette. Press Enter to open a result, or right-click it to copy its path or show it in File Explorer.

## Quick start

1. Enable Command Palette in PowerToys and make sure [Everything](https://www.voidtools.com/downloads/) 1.4 or 1.5 is running.
2. [Install EverythingPal from the Microsoft Store](https://apps.microsoft.com/detail/9NFD76MCDRJZ) on Windows 10 (version 2004 or later) or Windows 11, on x64 or ARM64.
3. Press **Win + Alt + Space**, type **Everything Search**, and select it. Start typing a file name to see matches. Try `ext:pdf "Annual Report"` to find PDFs with that phrase in their names.

## Search from the home screen

In **Command Palette settings → Extensions → Everything Search → Fallback commands**, enable the result and select **Include in global results**. You can then search directly from the home screen.

By default, EverythingPal shows one row. Press Enter on it to open the file or folder if there’s one match, or to see the full list if there are several. To change the sort order, result limit, or number of home rows, right-click **Everything Search** and open its settings. Reload the extensions after changing the row count.

## Pinyin search

With Everything 1.5, `pinyin-jian:nhsj` finds Chinese file names such as `你好世界测试.txt` by their initials. Use `pinyin-quan:nihaoshijie` to search by full pinyin. For the global pinyin setting and the Everything 1.4 + IbEverythingExt setup, see the [pinyin search notes (Chinese)](docs/research/notes/pinyin-search.md).

## Release status

Version **1.0.5.0** was certified and published to the Microsoft Store on 2026-12-30. This update includes:

- **Concurrent fallback search safety:** every search now has its own generation and rows/results publish in order, so an older query cannot restore an old file's primary action, menus, title, icon or shared page after a newer result.
- **Same-query refresh:** clearing the search box and pasting the same query again starts a fresh search, so newly created or renamed files are reflected instead of stale rows.
- **Folder Explorer fix:** `Show in File Explorer` now explicitly quotes folder paths too, including names containing a comma without spaces.
- No capability changes: `runFullTrust` only, no network capability, no data collection.

Verification for 1.0.5.0: Core tests **184/184**, Release builds for x64 and ARM64 with 0 warnings/errors, isolated concurrency/same-query integration tests, and a real Store 1.0.5.0 regression run. That run also found one drive-root edge case for “Show in File Explorer”; it is fixed on `main` and will ship in the next maintenance release.

See the [PowerToys 0.103 assessment (Chinese)](docs/research/powertoys-0.103-assessment.md) for details.

## To-do

- **Ship the drive-root Explorer fix in the next maintenance release (currently planned as 1.0.6.0):** Store **1.0.5.0** still opens Documents for “Show in File Explorer” on a drive root such as `E:\`. The fix is already on `main` (`ExplorerArguments.OpenFolder` now keeps one trailing separator instead of doubling it), but it is not in the Store 1.0.5.0 package; repackage and submit it in the next update.
- **Evaluate fallback v2 (after the official SDK ships):** consider migrating home results to `FallbackResultsItem`; weigh its own results section (placed after global results), old-host compatibility, and settings migration.
- **Optional, lower priority:** evaluate richer details via Adaptive Cards / `IDetails2` and other host features once the SDK supports them.

## Development

Requires the .NET 10 SDK, Windows SDK 10.0.26100, and Developer Mode.

```powershell
dotnet test tests\EverythingPal.Core.Tests\EverythingPal.Core.Tests.csproj -c Release -p:Platform=x64
pwsh -File scripts\deploy.ps1 -Configuration Release -RestartCmdPal
```

[Report an issue](https://github.com/czz404/EverythingPal/issues) · [Packaging guide (Chinese)](docs/store/packaging.md) · [MIT license](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.md)
