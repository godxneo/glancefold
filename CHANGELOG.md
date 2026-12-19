# Changelog

## v1.7.0
- Confirmation before launching programs, scripts and shortcuts.
- Tabs are retained when an external drive disconnects (F5 to retry after
  reconnecting); inaccessible paths are shown as unavailable with a reason.
- Merged "All" view deduplicates paths; folders opened via command-line
  argument become temporary tabs that don't overwrite saved folders.
- Keyboard shortcuts: Ctrl+F, Esc, F5, Alt+←/↑, Ctrl+Tab, arrows + Enter.
- Folder statistics continue past 10,000 items; incomplete sizes are never
  treated as exact when sorting.
- Virtualized card rendering with a bounded 128-thumbnail cache.
- Cover images: webp/avif extensions recognized.
- Source split into per-area files (Program/MainForm/Scanner/GalleryGrid/
  Tabs/Languages/ShellThumb) with a test suite (76 checks) and build.ps1.

## v1.6.0
- UI expanded to 10 languages: 中文， 繁體中文， English, 日本語， 한국어,
  Español, Deutsch, Français, Português, Русский. Follows the Windows
  language by default (Traditional Chinese detected for zh-TW/HK/MO),
  English fallback for unsupported languages.

## v1.5.0
- Multilingual UI: 中文 / English / 日本語, follows the Windows language by
  default, switchable in the top-right corner and remembered.

## v1.4.0
- Tab strip rewritten as a single owner-drawn, double-buffered control;
  fixes tab text disappearing / red blocks when switching at high DPI scaling.
- Only the active tab's cards are added to the UI; search is debounced;
  background cover/size updates are batched; covers render at display size.

## v1.3.0
- Defaults into the first folder's tab instead of the merged view.
- Per-tab independent navigation (click a folder to enter it in-tab,
  Back / Up buttons), per-tab search and sort state.
- 8 sort modes: name, size, modified date, type, file count.

## v1.2.0
- Cards render immediately; folder sizes and covers fill in in the
  background, so selecting a whole drive no longer shows a blank window.
- Browser-style tabs with close buttons; hidden/system folders skipped.

## v1.1.0
- Multiple folders can be selected and are shown together with a
  source-folder tag; drag-and-drop several folders at once.

## v1.0.0
- First release: pick a folder, browse it as a cover-card wall.
