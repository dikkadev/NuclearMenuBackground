# Main Menu Background Research

Status: WIP - initial implementation notes for the template background mod.

## Goal

Build a very small `Nuclear Option` mod that is useful on its own and also serves as a clean example of the project structure we want for future mods.

Feature scope for v1:

- replace the main menu background image
- let the player choose an image from disk
- fall back to the stock background when no custom image is set or loading fails

## Hook Points

- `MainMenu.Start()` is a good patch point for menu-scene setup
- the stock menu background sprite name appears in game assets as `MainMenuBackground309`

Implementation direction:

- patch `MainMenu.Start`
- clone an existing menu button to create a `Browse Background` action
- use `StandaloneFileBrowser.dll` from the game install for file picking
- find menu `Image` components using `MainMenuBackground309` and swap their sprite

## Notes

- the background target appears to be scene-driven rather than a strongly typed field on `MainMenu`
- sprite-name matching is simple and small, but may need updating if a future game patch renames the stock asset
