using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Pigeon.UI;
using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Reflection.Emit;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static TMPro.TMP_InputField;
using Button = Pigeon.UI.Button;
using Image = UnityEngine.UI.Image;
using Label = UnityEngine.UIElements.Label;
using Object = UnityEngine.Object;

namespace MycoModList.Patches;

[HarmonyPatch(typeof(StartMenu))]
public class StartMenuPatch
{
    public static StartMenu Instance;
    private static GameObject _startScreenButtonObj = null;
    private static GameObject _settingsTabObj = null;
    private static GameObject _settingsSectionObj = null;
    private static int _sectionButtonIndex = 0;
    private static bool _initialized = false;
    private static bool _startMenuButtonPressed = false;
    private static bool _editingConfigValue = false;

    [HarmonyPostfix]
    [HarmonyPatch("Update")]
    static void Update_Postfix(StartMenu __instance)
    {
        if (!_initialized && __instance.WindowSystem.gameObject.activeSelf)
        {
            _initialized = true;
            Instance = __instance;
            
            GameObject toCopy = GameObject.Find("Menu/StartScreen/Credits");
            _startScreenButtonObj = Object.Instantiate(toCopy);
            _startScreenButtonObj.transform.SetParent(__instance.WindowSystem.transform);
            _startScreenButtonObj.name = "Mods Button";
            _startScreenButtonObj.transform.localScale = Vector3.one;
            _startScreenButtonObj.transform.localPosition = new Vector3(toCopy.transform.localPosition.x, toCopy.transform.localPosition.y + 50f, toCopy.transform.localPosition.z);
            _startScreenButtonObj.transform.localRotation = Quaternion.identity;
            _startScreenButtonObj.GetComponentInChildren<TextMeshProUGUI>().text = "MODS";
            DefaultButton startScreenButton = _startScreenButtonObj.GetComponent<DefaultButton>();
            startScreenButton.OnClickUp = new UnityEvent();
            startScreenButton.OnClickUp.AddListener(() =>
            {
                _startMenuButtonPressed = true;
                StartMenu.Instance.OpenSettingsWindow();
            });

            // "yo can i copy your homework"
            // "sure but make sure to change it a bit"
            // https://github.com/Catalyss/PeakOption/blob/main/Core.cs#L28
            GameObject graphicsButtonObj = GameObject.Find("Menu/StartScreen/Settings/Graphics");

            if (graphicsButtonObj == null) return;

            var options = graphicsButtonObj.transform.parent.GetComponent<PlayerOptions>();
            _settingsSectionObj = options.transform.GetComponentInChildren<OptionsContainer>().gameObject;

            _settingsTabObj = Object.Instantiate(graphicsButtonObj, graphicsButtonObj.transform.parent);
            _settingsSectionObj = Object.Instantiate(__instance.settingsWindow.GetComponentInChildren<OptionsContainer>().gameObject, graphicsButtonObj.transform.parent);
            _settingsTabObj.name = "Mods";
            _settingsSectionObj.name = "Mods section";

            var rect = _settingsTabObj.GetComponent<RectTransform>();
            rect.anchoredPosition += new Vector2(0f, -96f);
            _settingsSectionObj.transform.localPosition = new Vector2(174.05f, -76f);

            var text = _settingsTabObj.transform.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null) 
                text.text = "MODS";

            var oldSections = options.sections;
            var newSections = new RectTransform[oldSections.Length + 1];
            Array.Copy(oldSections, newSections, oldSections.Length);
            newSections[oldSections.Length] = _settingsSectionObj.GetComponent<RectTransform>();
            options.sections = newSections;

            var oldButtons = options.sectionButtons;
            var newButtons = new DefaultButton[oldButtons.Length + 1];
            Array.Copy(oldButtons, newButtons, oldButtons.Length);
            newButtons[oldButtons.Length] = _settingsTabObj.GetComponent<DefaultButton>();
            options.sectionButtons = newButtons;

            var oldPositions = options.sectionPositions;
            var newPositions = new float[oldPositions.Length + 1];
            _sectionButtonIndex = newPositions.Length - 1;
            Array.Copy(oldPositions, newPositions, oldPositions.Length);
            newPositions[oldPositions.Length] = options.sectionXPos;
            options.sectionPositions = newPositions;

            var settingsTabButton = _settingsTabObj.GetComponent<DefaultButton>();
            settingsTabButton.OnClickUp = new UnityEvent();
            settingsTabButton.OnClickUp.AddListener(() => options.SetSection(_sectionButtonIndex));

            var itemsTransform = _settingsSectionObj.transform.GetChild(0);
            foreach(Transform transform in itemsTransform)
            {
                Object.Destroy(transform.gameObject);
            }

            CreateModList(ModManager.Mods);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch("OnDestroy")]
    static void OnDestroy_Prefix()
    {
        Object.Destroy(_startScreenButtonObj);
        Object.Destroy(_settingsTabObj);
        Object.Destroy(_settingsSectionObj);
        _sectionButtonIndex = 0;
        _initialized = false;
    }

    private static Dictionary<string, List<string>> ParseModConfig(string configPath)
    {
        var entries = new Dictionary<string, List<string>>();
        string currentSection = "";

        foreach (var line in File.ReadLines(configPath))
        {
            if (line.StartsWith("#") || string.IsNullOrWhiteSpace(line))
                continue;

            if (line.StartsWith("[") && line.EndsWith("]"))
            {
                currentSection = line.Trim();
                if (!entries.ContainsKey(currentSection))
                    entries[currentSection] = [];
            }
            else if (line.Contains("="))
            {
                if (!entries.ContainsKey(currentSection))
                    entries[currentSection] = [];

                entries[currentSection].Add(line.Trim());
            }
        }

        return entries;
    }

    public static bool IsEditingConfigValue() { return _editingConfigValue; }
    
    static void CreateModList(IReadOnlyList<ModInfo> mods)
    {
        Transform items = _settingsSectionObj.transform.GetChild(0);
        RectTransform panelRect = items.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 1);
        panelRect.anchorMax = new Vector2(0.5f, 1);
        panelRect.pivot = new Vector2(0f, 1);
        panelRect.anchoredPosition = Vector2.zero;
        items.transform.localPosition += new Vector3(200f, 0f, 0f);

        VerticalLayoutGroup layout = items.GetComponent<VerticalLayoutGroup>();
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 20;
        layout.padding = new RectOffset(0, 0, (int)layout.spacing, 0);

        foreach (ModInfo mod in mods)
        {
            GameObject titleObj = new GameObject(mod.Name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(items, false);
            var titleText = titleObj.GetComponent<TextMeshProUGUI>();
            titleText.text = $"<b>{mod.Name}</b>";
            if (mod.IsSandbox)
                titleText.text += $" <size=50%>[<i><color=#FF0000>Sandbox</color></i>]</size>";
            titleText.fontSize = 28;
            titleText.color = Color.yellow;
            titleText.alignment = TextAlignmentOptions.Center;
            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.sizeDelta = new Vector2(600, -1);
            var titleLayout = titleObj.AddComponent<LayoutElement>();
            titleLayout.preferredWidth = 600;
            titleLayout.minHeight = 40;
            titleObj.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject modContent = new GameObject(mod.Name + " content", typeof(RectTransform), typeof(VerticalLayoutGroup));
            modContent.transform.SetParent(items, false);
            var modContentRect = modContent.GetComponent<RectTransform>();
            modContentRect.sizeDelta = new Vector2(500f, -1f);
            modContentRect.anchorMin = new Vector2(0.5f, 1);
            modContentRect.anchorMax = new Vector2(0.5f, 1);
            modContentRect.pivot = new Vector2(0.5f, 1);
            modContentRect.anchoredPosition = Vector2.zero;
            var modLayout = modContent.GetComponent<VerticalLayoutGroup>();
            modLayout.childControlHeight = true;
            modLayout.childForceExpandHeight = false;
            modLayout.spacing = 28;

            string configPath = Path.Combine(Paths.ConfigPath, mod.Name + ".cfg");
            if (File.Exists(configPath))
            {
                foreach (var section in ParseModConfig(configPath))
                {
                    GameObject sectionLabel = new GameObject($"Section: {section.Key}", typeof(TextMeshProUGUI));
                    sectionLabel.transform.SetParent(modContent.transform, false);
                    sectionLabel.GetComponent<RectTransform>().sizeDelta = new Vector2(600, -1);

                    var sectionText = sectionLabel.GetComponent<TextMeshProUGUI>();
                    sectionText.text = $"<i>{section.Key}</i>";
                    sectionText.fontSize = 22;
                    sectionText.color = Color.cyan;

                    var layoutElem = sectionLabel.AddComponent<LayoutElement>();
                    layoutElem.preferredWidth = 600;
                    layoutElem.preferredHeight = -1;
                    layoutElem.minHeight = 28;

                    foreach (var entry in section.Value)
                    {
                        string key = entry.Substring(0, entry.LastIndexOf('=') - 1);
                        string value = entry.Substring(entry.LastIndexOf('=') + 2);
                        var configFilePath = Path.Combine(Paths.ConfigPath, mod.Name + ".cfg");
                        var configFile = new ConfigFile(configFilePath, true);
                        var configEntry = configFile.Bind(section.Key.Trim('[', ']'), key, value);
                        string rawEntryValue = configEntry.Value;
                        Type entryType = typeof(string);

                        GameObject entryObj = new GameObject("Entry");
                        entryObj.transform.SetParent(modContent.transform, false);

                        GameObject entryLeftObj = new GameObject("Left", typeof(TextMeshProUGUI));
                        entryLeftObj.transform.SetParent(entryObj.transform, false);
                        var entryLeftText = entryLeftObj.GetComponent<TextMeshProUGUI>();
                        entryLeftText.text = entry.Substring(0, entry.LastIndexOf('=') - 1);
                        entryLeftText.fontSize = 16;
                        entryLeftText.color = Color.white;
                        entryLeftText.enableWordWrapping = true;

                        GameObject entryRightObj = new GameObject("Right");
                        entryRightObj.transform.SetParent(entryObj.transform, false);

                        GameObject valueObj = new GameObject("Value", typeof(RectTransform));
                        valueObj.transform.SetParent(entryRightObj.transform, false);
                        var valueLayout = valueObj.AddComponent<LayoutElement>();
                        valueLayout.minHeight = 36;
                        valueLayout.preferredWidth = 250;
                        var fitter = valueObj.AddComponent<ContentSizeFitter>();
                        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

                        GameObject entryRightTextAreaObj = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
                        entryRightTextAreaObj.transform.SetParent(valueObj.transform, false);
                        // todo: fix mask being to narrow


                        GameObject entryRightTextObj = new GameObject("Text", typeof(TextMeshProUGUI));
                        entryRightTextObj.transform.SetParent(entryRightTextAreaObj.transform, false);
                        var entryRightText = entryRightTextObj.GetComponent<TextMeshProUGUI>();
                        entryRightText.fontSize = 18;
                        entryRightText.color = Color.white;

                        // i am not sorry for this sins below
                        if(bool.TryParse(rawEntryValue, out var _))
                            entryType = typeof(bool);
                        else if(int.TryParse(rawEntryValue, out var _))
                            entryType = typeof(int);
                        if(float.TryParse(rawEntryValue, out var _))
                            entryType = typeof(float);

                        if (entryType != typeof(bool))
                        {
                            var inputField = valueObj.AddComponent<TMP_InputField>();
                            inputField.interactable = true;
                            inputField.lineType = LineType.SingleLine;
                            inputField.textViewport = entryRightTextAreaObj.GetComponent<RectTransform>();
                            inputField.textComponent = entryRightText;
                            inputField.text = value;
                            inputField.navigation = new Navigation { mode = Navigation.Mode.None };

                            inputField.onSelect.AddListener(_ =>
                            {
                                _editingConfigValue = true;
                            });
                            inputField.onEndEdit.AddListener(newValue =>
                            {
                                if (newValue != configEntry.Value && newValue != string.Empty)
                                {
                                    configEntry.Value = newValue;
                                    entryRightText.text = newValue;

                                    configEntry.ConfigFile.Save();
                                    Plugin.Logger.LogInfo($"Saved {section.Key} {key} = {newValue} to {mod.Name}.cfg");

                                    Global.Instance.PitchRTPC.SetValue(StartMenu.Instance.gameObject,
                                        UnityEngine.Random.Range(0.46f, 0.55f));
                                    Global.PlayClickSound(UISound.Close);

                                    _editingConfigValue = false;
                                }
                            });

                            if (entryType == typeof(int))
                            {
                                inputField.contentType = ContentType.IntegerNumber;
                            }
                            else if (entryType == typeof(float) || entryType == typeof(double))
                            {
                                inputField.contentType = ContentType.DecimalNumber;
                            }
                            else
                            {
                                inputField.contentType = ContentType.Standard;
                            }

                            GameObject valueBgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
                            valueBgObj.transform.SetParent(valueObj.transform, false);
                            var bgImage = valueBgObj.GetComponent<Image>();
                            bgImage.color = new Color(0f, 0f, 0f, 0.33f);
                            var valueBgRect = valueBgObj.GetComponent<RectTransform>();
                            valueBgRect.anchorMin = Vector2.zero;
                            valueBgRect.anchorMax = Vector2.one;
                            valueBgRect.offsetMin = Vector2.zero;
                            valueBgRect.offsetMax = Vector2.zero;
                            valueBgObj.transform.localPosition = new Vector3(0f, entryLeftText.fontSize, 0f);
                        }
                        else
                        {
                            GameObject keyObj = new GameObject(key, typeof(RectTransform));
                            keyObj.transform.SetParent(valueObj.transform, false);
                            var keyRect = keyObj.GetComponent<RectTransform>();
                            keyRect.anchorMin = new Vector2(0, 1);
                            keyRect.anchorMax = new Vector2(0, 1);
                            keyRect.pivot = Vector2.one;
                            keyRect.sizeDelta = new Vector2(250, 36);

                            GameObject buttonSubObj = new GameObject("Button", typeof(RectTransform), typeof(Image));
                            buttonSubObj.transform.SetParent(keyObj.transform, false);
                            buttonSubObj.transform.localScale = Vector3.one;
                            buttonSubObj.transform.localPosition = new Vector3(-234f, -20f, 0f);
                            buttonSubObj.transform.localRotation = Quaternion.identity;
                            var buttonRect = buttonSubObj.GetComponent<RectTransform>();
                            buttonRect.sizeDelta = new Vector2(120f, -12f);
                            buttonRect.offsetMax = new Vector2(-24f, -6f);
                            buttonRect.offsetMin = new Vector2(-144f, 6f);
                            buttonRect.anchorMax = new Vector2(0.5f, 1f);
                            buttonRect.anchorMin = new Vector2(0.5f, 0f);
                            buttonRect.pivot = new Vector2(0.5f, 0.5f);
                            buttonRect.anchoredPosition = new Vector2(-84f, 0f);
                            var buttonImage = buttonSubObj.GetComponent<Image>();

                            GameObject valueTextSubObj = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI));
                            valueTextSubObj.transform.SetParent(keyObj.transform, false);
                            valueTextSubObj.transform.localScale = Vector3.one;
                            valueTextSubObj.transform.localPosition = new Vector3(-60f, -20f, 0f);
                            valueTextSubObj.transform.localRotation = Quaternion.identity;
                            var valueText = valueTextSubObj.GetComponent<TextMeshProUGUI>();
                            valueText.text = key;
                            valueText.color = new Color(0.9434f, 0.9434f, 0.9434f, 1f);
                            valueText.fontSizeMin = 18f;
                            valueText.fontSizeMax = 72f;
                            valueText.fontSize = 22f;
                            valueText.autoSizeTextContainer = true;
                            valueText.enableWordWrapping = false;

                            GameObject iconSubObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                            iconSubObj.transform.SetParent(buttonSubObj.transform, false);
                            iconSubObj.transform.localScale = Vector3.one;
                            iconSubObj.transform.localPosition = Vector3.zero;
                            iconSubObj.transform.localRotation = Quaternion.identity;
                            var iconRect = iconSubObj.GetComponent<RectTransform>();
                            iconRect.sizeDelta = new Vector2(22f, 22f);
                            var iconImage = iconSubObj.GetComponent<Image>();
                            iconImage.sprite = GameObject.Find("Menu/StartScreen/Settings/Graphics/Items/VSync/Button/Icon").GetComponent<Image>().sprite;
                            iconImage.color = Color.white;

                            var toggleOption = keyObj.AddComponent<ToggleOption>();
                            toggleOption.enabled = false;
                            toggleOption.id = $"{mod.Name}/{key}";
                            toggleOption.valueType = Option.ValueType.Bool;
                            toggleOption.icon = iconImage;
                            toggleOption.minValue = 0f;
                            toggleOption.maxValue = 1f;
                            toggleOption.nameText = valueText; // idk but it doesnt format nicely without
                            toggleOption.defaultValue = configEntry.Value == "true" ? 1.0f : 0.0f;
                            toggleOption.remapDisplayedValue = false;
                            toggleOption.roundDigits = 0;
                            toggleOption.remappedDisplayBounds = Vector2.one;
                            toggleOption.roundValueTextToInt = false;
                            toggleOption.roundValueToN = 0.5f;
                            toggleOption.valueText = valueText;
                            toggleOption.applyValue = new UnityEvent<float>();
                            toggleOption.applyValue.AddListener((f) =>
                            {
                                toggleOption.SetText(f);
                                configEntry.Value = Math.Abs(f - 1.0f) < 0.001f ? "true" : "false";
                                configEntry.ConfigFile.Save();
                                Plugin.Logger.LogInfo($"Saved {section.Key} {key} = {configEntry.Value} to {mod.Name}.cfg");

                                Global.Instance.PitchRTPC.SetValue(StartMenu.Instance.gameObject,
                                    UnityEngine.Random.Range(0.46f, 0.55f));
                                Global.PlayClickSound(UISound.Close);
                            });
                            toggleOption.onValueLoaded = new UnityEvent<float>();
                            toggleOption.enabled = true;

                            var defaultButton = keyObj.AddComponent<DefaultButton>();
                            defaultButton.mainGraphic = buttonImage;
                            defaultButton.secondaryGraphic = iconImage;
                            defaultButton.clickColor = new Color(0.9434f, 0.9434f, 0.9434f, 1f);
                            defaultButton.hoverColor = new Color(0.6353f, 0.1765f, 0.098f, 1f);
                            defaultButton.defaultColor = Color.white;
                            defaultButton.onlyClickUpIfHovering = true;
                            defaultButton.OnClickUp = new UnityEvent();
                            defaultButton.OnClickUp.AddListener(() =>
                            {
                                float f = toggleOption.valueText.text == "ON" ? 0.0f : 1.0f;
                                toggleOption.applyValue.Invoke(f);
                            });
                            buttonImage.color = new Color(1f, 0f, 0.0549f, 1f);
                            var rectOutline = keyObj.AddComponent<RectOutline>();
                            rectOutline.color = new Color(0.9434f, 0.9434f, 0.9434f, 1f);
                            rectOutline.thickness = 3.0f;

                            keyObj.transform.localPosition = new Vector3(200f, 68f, 0f);
                        }

                        var entryLayoutElem = entryObj.AddComponent<LayoutElement>();
                        entryLayoutElem.preferredWidth = 400;
                        entryLayoutElem.minHeight = 36;

                        entryRightObj.transform.localPosition = new Vector3(150f, 0f, 0f);
                        entryRightTextObj.transform.localPosition = new Vector3(50f, 0f, 0f);
                        entryLeftObj.transform.localPosition = new Vector3(-100f, 0f, 0f);
                    }
                }
            }
            else
            {
                GameObject noConfigObj = new GameObject("NoConfig", typeof(TextMeshProUGUI));
                noConfigObj.transform.SetParent(modContent.transform, false);

                var noConfigText = noConfigObj.GetComponent<TextMeshProUGUI>();
                noConfigText.text = "(No config found)";
                noConfigText.fontSize = 18;
                noConfigText.color = Color.gray;

                var layoutElem = noConfigObj.AddComponent<LayoutElement>();
                layoutElem.preferredWidth = 600;
                layoutElem.preferredHeight = -1;
                layoutElem.minHeight = 28;
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch("OpenSettingsWindow")]
    static void OpenSettingsWindow_Postfix()
    {
        if (_startMenuButtonPressed)
        {
            _settingsTabObj.GetComponent<DefaultButton>()?.OnClickUp.Invoke();
            _startMenuButtonPressed = false;
        }
    }
}

public class CoroutineRunner : MonoBehaviour
{
    private static CoroutineRunner _instance;

    public static CoroutineRunner Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("CoroutineRunner");
                GameObject.DontDestroyOnLoad(go);
                _instance = go.AddComponent<CoroutineRunner>();
            }
            return _instance;
        }
    }
}