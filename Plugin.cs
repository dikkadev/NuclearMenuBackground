using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace NuclearMenuBackground
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance { get; private set; } = null!;

        private Harmony? _harmony;

        internal ConfigEntry<string> CustomImagePath { get; private set; } = null!;
        internal ManualLogSource Log => Logger;

        private void Awake()
        {
            Instance = this;
            CustomImagePath = Config.Bind(
                "General",
                "Custom Image Path",
                string.Empty,
                "Absolute path to the image used for the main menu background. Leave blank to use the game's default background."
            );

            _harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
            _harmony.PatchAll();

            Logger.LogInfo($"Loaded {MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION}");
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
            MainMenuBackgroundController.DisposeLoadedImage();
        }
    }
}
