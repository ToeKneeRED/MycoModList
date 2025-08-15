using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using MycoModList.Patches;
using Pigeon.UI;
using UnityEngine.EventSystems;

namespace MycoModList;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    public new static ManualLogSource Logger;

    private Harmony _harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
    private ConfigEntry<int> _intEntry;
    private ConfigEntry<bool> _boolEntry;
    private ConfigEntry<string> _stringEntry;

    private void Awake()
    {
        Logger = base.Logger;

        _harmony.PatchAll(typeof(StartMenuPatch));

        Logger.LogInfo($"{MyPluginInfo.PLUGIN_GUID} loaded!");
    }
}