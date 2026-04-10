using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using HarmonyLib;
using SFB;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NuclearMenuBackground
{
    [HarmonyPatch(typeof(MainMenu), "Start")]
    internal static class MainMenuPatch
    {
        private static void Postfix(MainMenu __instance)
        {
            MainMenuBackgroundController.Tick(__instance);
        }
    }

    [HarmonyPatch(typeof(MainMenu), "Update")]
    internal static class MainMenuUpdatePatch
    {
        private static void Postfix(MainMenu __instance)
        {
            MainMenuBackgroundController.Tick(__instance);
        }
    }

    internal static class MainMenuBackgroundController
    {
        private const string DefaultBackgroundSpritePrefix = "MainMenuBackground";
        private const string BrowseButtonName = "CustomBackgroundBrowseButton";
        private static readonly ExtensionFilter[] ImageFilters =
        {
            new ExtensionFilter("Image Files", "png", "jpg", "jpeg", "bmp", "gif", "tga"),
        };

        private static readonly Dictionary<int, Sprite> DefaultSprites = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Texture> DefaultTextures = new Dictionary<int, Texture>();

        private static Texture2D? _loadedTexture;
        private static Sprite? _loadedSprite;
        private static string? _loadedImagePath;
        private static bool _loggedImageTargets;
        private static bool _loggedRawImageTargets;
        private static MainMenu? _currentMainMenu;

        internal static void Tick(MainMenu mainMenu)
        {
            _currentMainMenu = mainMenu;
            EnsureBrowseButton(mainMenu);
            ApplyConfiguredBackground(mainMenu);
        }

        internal static void EnsureBrowseButton(MainMenu mainMenu)
        {
            var missionsButton = AccessTools.Field(typeof(MainMenu), "missionsButton")?.GetValue(mainMenu) as Button;
            if (missionsButton == null)
            {
                Plugin.Instance.Log.LogWarning("Could not find the missions button to clone for the background picker.");
                return;
            }

            if (missionsButton.transform.parent.Find(BrowseButtonName) != null)
            {
                return;
            }

            var browseButtonObject = UnityEngine.Object.Instantiate(missionsButton.gameObject, missionsButton.transform.parent);
            browseButtonObject.name = BrowseButtonName;
            browseButtonObject.transform.SetAsLastSibling();

            var browseButton = browseButtonObject.GetComponent<Button>();
            browseButton.onClick = new Button.ButtonClickedEvent();
            browseButton.onClick.AddListener(OpenImagePicker);

            SetButtonLabel(browseButtonObject, "Browse Background");
        }

        internal static void ApplyConfiguredBackground(MainMenu mainMenu)
        {
            var imagePath = Plugin.Instance.CustomImagePath.Value.Trim();
            if (!TryLoadSprite(imagePath, out var customSprite, out var customTexture))
            {
                RestoreDefaultBackgrounds(mainMenu);
                return;
            }

            foreach (var image in FindTargetImages(mainMenu))
            {
                image.sprite = customSprite;
                image.SetAllDirty();
            }

            foreach (var rawImage in FindTargetRawImages(mainMenu))
            {
                rawImage.texture = customTexture;
                rawImage.SetAllDirty();
            }
        }

        internal static void DisposeLoadedImage()
        {
            if (_loadedSprite != null)
            {
                UnityEngine.Object.Destroy(_loadedSprite);
                _loadedSprite = null;
            }

            if (_loadedTexture != null)
            {
                UnityEngine.Object.Destroy(_loadedTexture);
                _loadedTexture = null;
            }

            _loadedImagePath = null;
        }

        private static void OpenImagePicker()
        {
            var initialDirectory = GetInitialDirectory(Plugin.Instance.CustomImagePath);
            var selectedPaths = StandaloneFileBrowser.OpenFilePanel("Select Menu Background", initialDirectory, ImageFilters, false);
            if (selectedPaths.Length == 0 || string.IsNullOrWhiteSpace(selectedPaths[0]))
            {
                return;
            }

            Plugin.Instance.CustomImagePath.Value = selectedPaths[0];
            Plugin.Instance.Config.Save();
            if (_currentMainMenu != null)
            {
                ApplyConfiguredBackground(_currentMainMenu);
            }
        }

        private static void RestoreDefaultBackgrounds(MainMenu mainMenu)
        {
            foreach (var image in FindTargetImages(mainMenu))
            {
                if (DefaultSprites.TryGetValue(image.GetInstanceID(), out var defaultSprite))
                {
                    image.sprite = defaultSprite;
                    image.SetAllDirty();
                }
            }

            foreach (var rawImage in FindTargetRawImages(mainMenu))
            {
                if (DefaultTextures.TryGetValue(rawImage.GetInstanceID(), out var defaultTexture))
                {
                    rawImage.texture = defaultTexture;
                    rawImage.SetAllDirty();
                }
            }
        }

        private static bool TryLoadSprite(string imagePath, out Sprite? sprite, out Texture2D? texture)
        {
            sprite = null;
            texture = null;
            if (string.IsNullOrWhiteSpace(imagePath))
            {
                return false;
            }

            if (_loadedSprite != null && string.Equals(_loadedImagePath, imagePath, StringComparison.OrdinalIgnoreCase))
            {
                sprite = _loadedSprite;
                texture = _loadedTexture;
                return true;
            }

            if (!File.Exists(imagePath))
            {
                Plugin.Instance.Log.LogWarning($"Configured background image was not found: {imagePath}");
                DisposeLoadedImage();
                return false;
            }

            try
            {
                var imageBytes = File.ReadAllBytes(imagePath);
                var loadedTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(loadedTexture, imageBytes, false))
                {
                    UnityEngine.Object.Destroy(loadedTexture);
                    Plugin.Instance.Log.LogWarning($"Failed to decode image file: {imagePath}");
                    DisposeLoadedImage();
                    return false;
                }

                DisposeLoadedImage();

                loadedTexture.name = Path.GetFileName(imagePath);
                _loadedTexture = loadedTexture;
                _loadedSprite = Sprite.Create(loadedTexture, new Rect(0f, 0f, loadedTexture.width, loadedTexture.height), new Vector2(0.5f, 0.5f), 100f);
                _loadedSprite.name = loadedTexture.name;
                _loadedImagePath = imagePath;
                sprite = _loadedSprite;
                texture = _loadedTexture;
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Instance.Log.LogWarning($"Failed to load configured background image '{imagePath}': {ex.Message}");
                DisposeLoadedImage();
                return false;
            }
        }

        private static List<Image> FindTargetImages(MainMenu mainMenu)
        {
            var allImages = UnityEngine.Object.FindObjectsOfType<Image>(true);
            var explicitTargets = new List<Image>();
            var fallbackTargets = new List<Image>();

            foreach (var image in allImages)
            {
                if (image.gameObject.scene != mainMenu.gameObject.scene)
                {
                    continue;
                }

                var instanceId = image.GetInstanceID();
                if (!DefaultSprites.ContainsKey(instanceId) && image.sprite != null)
                {
                    DefaultSprites[instanceId] = image.sprite;
                }

                if (HasMainMenuBackgroundSprite(image))
                {
                    explicitTargets.Add(image);
                    continue;
                }

                if (LooksLikeLargeBackground(image.gameObject.name, image.rectTransform))
                {
                    fallbackTargets.Add(image);
                }
            }

            if (!_loggedImageTargets)
            {
                _loggedImageTargets = true;
                Plugin.Instance.Log.LogInfo($"Image background candidates: explicit={explicitTargets.Count}, fallback={fallbackTargets.Count}");
            }

            return explicitTargets.Count > 0 ? explicitTargets : fallbackTargets;
        }

        private static List<RawImage> FindTargetRawImages(MainMenu mainMenu)
        {
            var targets = new List<RawImage>();
            foreach (var rawImage in UnityEngine.Object.FindObjectsOfType<RawImage>(true))
            {
                if (rawImage.gameObject.scene != mainMenu.gameObject.scene)
                {
                    continue;
                }

                if (!LooksLikeLargeBackground(rawImage.gameObject.name, rawImage.rectTransform))
                {
                    continue;
                }

                var instanceId = rawImage.GetInstanceID();
                if (!DefaultTextures.ContainsKey(instanceId) && rawImage.texture != null)
                {
                    DefaultTextures[instanceId] = rawImage.texture;
                }

                targets.Add(rawImage);
            }

            if (!_loggedRawImageTargets)
            {
                _loggedRawImageTargets = true;
                Plugin.Instance.Log.LogInfo($"RawImage background candidates: {targets.Count}");
            }

            return targets;
        }

        private static string GetInitialDirectory(ConfigEntry<string> imagePathConfig)
        {
            var configuredPath = imagePathConfig.Value.Trim();
            if (!string.IsNullOrWhiteSpace(configuredPath) && File.Exists(configuredPath))
            {
                return Path.GetDirectoryName(configuredPath) ?? string.Empty;
            }

            return Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        }

        private static void SetButtonLabel(GameObject buttonObject, string text)
        {
            var tmpLabel = buttonObject.GetComponentInChildren<TMP_Text>(true);
            if (tmpLabel != null)
            {
                tmpLabel.text = text;
                return;
            }

            var label = buttonObject.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.text = text;
            }
        }

        private static bool HasMainMenuBackgroundSprite(Image image)
        {
            return image.sprite != null
                && image.sprite.name.IndexOf(DefaultBackgroundSpritePrefix, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool LooksLikeLargeBackground(string objectName, RectTransform rectTransform)
        {
            if (objectName.IndexOf("background", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            var rect = rectTransform.rect;
            return rect.width * rect.height >= 50000f;
        }
    }
}
