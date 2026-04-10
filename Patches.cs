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
    [HarmonyPatch(typeof(MainMenu), nameof(MainMenu.Start))]
    internal static class MainMenuPatch
    {
        private static void Postfix(MainMenu __instance)
        {
            MainMenuBackgroundController.EnsureBrowseButton(__instance);
            MainMenuBackgroundController.ApplyConfiguredBackground();
        }
    }

    internal static class MainMenuBackgroundController
    {
        private const string DefaultBackgroundSpriteName = "MainMenuBackground309";
        private const string BrowseButtonName = "CustomBackgroundBrowseButton";
        private static readonly ExtensionFilter[] ImageFilters =
        {
            new ExtensionFilter("Image Files", "png", "jpg", "jpeg", "bmp", "gif", "tga"),
        };

        private static readonly Dictionary<int, Sprite> DefaultSprites = new Dictionary<int, Sprite>();

        private static Texture2D? _loadedTexture;
        private static Sprite? _loadedSprite;
        private static string? _loadedImagePath;

        internal static void EnsureBrowseButton(MainMenu mainMenu)
        {
            var missionsButton = AccessTools.Field(typeof(MainMenu), "missionsButton")?.GetValue(mainMenu) as Button;
            if (missionsButton == null)
            {
                Plugin.Instance.Logger.LogWarning("Could not find the missions button to clone for the background picker.");
                return;
            }

            if (missionsButton.transform.parent.Find(BrowseButtonName) != null)
            {
                return;
            }

            var browseButtonObject = UnityEngine.Object.Instantiate(missionsButton.gameObject, missionsButton.transform.parent);
            browseButtonObject.name = BrowseButtonName;
            browseButtonObject.transform.SetSiblingIndex(missionsButton.transform.GetSiblingIndex() + 1);

            var browseButton = browseButtonObject.GetComponent<Button>();
            browseButton.onClick = new Button.ButtonClickedEvent();
            browseButton.onClick.AddListener(OpenImagePicker);

            SetButtonLabel(browseButtonObject, "Browse Background");
        }

        internal static void ApplyConfiguredBackground()
        {
            var imagePath = Plugin.Instance.CustomImagePath.Value.Trim();
            if (!TryLoadSprite(imagePath, out var customSprite))
            {
                RestoreDefaultBackgrounds();
                return;
            }

            foreach (var image in FindTargetImages())
            {
                image.sprite = customSprite;
                image.SetAllDirty();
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
            ApplyConfiguredBackground();
        }

        private static void RestoreDefaultBackgrounds()
        {
            foreach (var image in FindTargetImages())
            {
                if (DefaultSprites.TryGetValue(image.GetInstanceID(), out var defaultSprite))
                {
                    image.sprite = defaultSprite;
                    image.SetAllDirty();
                }
            }
        }

        private static bool TryLoadSprite(string imagePath, out Sprite? sprite)
        {
            sprite = null;
            if (string.IsNullOrWhiteSpace(imagePath))
            {
                return false;
            }

            if (_loadedSprite != null && string.Equals(_loadedImagePath, imagePath, StringComparison.OrdinalIgnoreCase))
            {
                sprite = _loadedSprite;
                return true;
            }

            if (!File.Exists(imagePath))
            {
                Plugin.Instance.Logger.LogWarning($"Configured background image was not found: {imagePath}");
                DisposeLoadedImage();
                return false;
            }

            try
            {
                var imageBytes = File.ReadAllBytes(imagePath);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(texture, imageBytes, false))
                {
                    UnityEngine.Object.Destroy(texture);
                    Plugin.Instance.Logger.LogWarning($"Failed to decode image file: {imagePath}");
                    DisposeLoadedImage();
                    return false;
                }

                DisposeLoadedImage();

                texture.name = Path.GetFileName(imagePath);
                _loadedTexture = texture;
                _loadedSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                _loadedSprite.name = texture.name;
                _loadedImagePath = imagePath;
                sprite = _loadedSprite;
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Instance.Logger.LogWarning($"Failed to load configured background image '{imagePath}': {ex.Message}");
                DisposeLoadedImage();
                return false;
            }
        }

        private static List<Image> FindTargetImages()
        {
            var targets = new List<Image>();
            foreach (var image in UnityEngine.Object.FindObjectsOfType<Image>(true))
            {
                if (image.sprite == null || image.sprite.name != DefaultBackgroundSpriteName)
                {
                    continue;
                }

                var instanceId = image.GetInstanceID();
                if (!DefaultSprites.ContainsKey(instanceId))
                {
                    DefaultSprites[instanceId] = image.sprite;
                }

                targets.Add(image);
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
    }
}
