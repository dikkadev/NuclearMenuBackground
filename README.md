# NuclearMenuBackground

`NuclearMenuBackground` is a client-side `Nuclear Option` mod that replaces the main menu background with an image from the player's PC.

If no image is configured, the file is missing, or the image fails to load, the game keeps using its normal default background.

## Features

- Adds a `Browse Background` button to the main menu
- Lets the player pick a local image file with a native file picker
- Stores the selected file path in BepInEx config
- Falls back to the stock `Nuclear Option` menu background automatically

## How It Works

The mod patches `MainMenu.Start`, clones an existing menu button for a small browse action, and swaps any menu `Image` that uses the stock `MainMenuBackground309` sprite.

That makes this project a compact example of the mod structure used in this workspace:

- BepInEx plugin bootstrap in `Plugin.cs`
- Harmony hook and feature logic in `Patches.cs`
- simple config-backed behavior

## Requirements

- `Nuclear Option`
- `BepInEx 5`

BepInEx install guide:

- https://docs.bepinex.dev/articles/user_guide/installation/index.html

## Installation

1. Install BepInEx for `Nuclear Option`.
2. Download a release archive from GitHub releases.
3. Extract the `NuclearMenuBackground` folder into `BepInEx/plugins/`.

The final layout should look like this:

```text
BepInEx/
  plugins/
    NuclearMenuBackground/
      NuclearMenuBackground.dll
```

## Configuration

Config entries are created automatically after the mod loads.

Main config file:

- `BepInEx/config/dev.dikka.nuclearmenubackground.cfg`

You can configure the mod through the config file directly, but the normal path is to click `Browse Background` from the main menu once the mod is installed.

Example config:

```ini
[General]
## Absolute path to the image used for the main menu background. Leave blank to use the game's default background.
# Setting type: String
# Default value:
Custom Image Path = C:\Users\You\Pictures\menu-background.png
```

## Limitations

- This currently targets the stock main menu background sprite only.
- The browse button only appears in the main menu scene.
- If the game changes the menu sprite name in a future update, the target lookup may need to be adjusted.

## Local Development Install

For local installs during development:

1. Copy `.env.example` to `.env`
2. Set `STEAMAPPS_DIR`
3. Run:

```bash
./scripts/install-mod.sh -v
```

## Building

This project builds against your local `Nuclear Option` and `BepInEx` assemblies.

Standard local build:

```bash
dotnet build NuclearMenuBackground.csproj -c Release
```

Build output:

- `bin/Release/NuclearMenuBackground.dll`

## Creating A Release

This project uses a local release script, like the other mod in this workspace.

Release script:

- `scripts/create-release.sh`

Example:

```bash
./scripts/create-release.sh
```

That script will:

- build `Release`
- package `NuclearMenuBackground.dll` and `README.md`
- read the release version from `NuclearMenuBackground.csproj`
- stop if that GitHub release tag already exists
- create a GitHub release with `gh`
