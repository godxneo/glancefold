# Contributing

Thanks for your interest in GlanceFold!

## Build

On Windows with Visual Studio 2022 / Build Tools, in `src/GlanceFold`:

```powershell
.\build.ps1          # build
.\build.ps1 -Test    # build and run tests
```

No NuGet packages. See `src/GlanceFold/BUILD.md` for the file layout.

The app targets .NET Framework 4.8 so it runs on stock Windows 10/11.
Please keep it that way unless there is a strong reason to change: the
"single tiny exe, nothing to install" property is a core feature.

## Adding a language

1. In `src/GlanceFold/Languages.cs`, find the `L10n` class.
2. Add your language code/name to `Codes`/`Names` and a column to every
   row of the string table, plus the sort-option and kind tables.
3. System-language detection in `L10n.Load` picks it up automatically
   for matching Windows locales (English fallback otherwise).
4. Run `.\build.ps1 -Test` — the layout checks cover every language.

## Guidelines

- Keep the app fully offline: no network calls, no telemetry.
- Keep startup and tab switching fast: list first, compute sizes and
  thumbnails in the background.
- Test with a whole drive selected (e.g. `D:\`) — that is the stress case
  this app is designed for.
