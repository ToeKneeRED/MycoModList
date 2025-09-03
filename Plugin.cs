using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using MycoModList.Patches;
using Pigeon.UI;
using UnityEngine.EventSystems;

namespace MycoModList;

[MycoMod(null, ModFlags.IsClientSide)]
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
        _harmony.PatchAll(typeof(StartMenuUpdateTranspiler));

        Config.Bind("General", "int1", 100, "lmao1");
        Config.Bind("General", "string1", "asdf", "lmao2");
        Config.Bind("General", "bool1", true, "lmao3");
        Config.Bind("UI", "int2", 50, "lmao4");
        Config.Bind("UI", "string2", "asdf2", "lmao5");
        Config.Bind("Gameplay", "int1", 100, "lmao");

        Logger.LogInfo($"{MyPluginInfo.PLUGIN_GUID} loaded!");
    }
}