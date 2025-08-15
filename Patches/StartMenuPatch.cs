using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using HarmonyLib;
using Pigeon.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static TMPro.TMP_InputField;
using Object = UnityEngine.Object;
using Rect = Pigeon.UI.Rect;

namespace MycoModList.Patches;

[HarmonyPatch(typeof(StartMenu))]
public class StartMenuPatch
{
    private static GameObject _startScreenButtonObj = null;
    private static GameObject _settingsTabObj = null;
    private static GameObject _settingsSectionObj = null;
    private static int _sectionButtonIndex = 0;
    private static bool _initialized = false;

    [HarmonyPostfix]
    [HarmonyPatch("Update")]
    static void Update_Postfix(StartMenu __instance)
    {
        if (!_initialized && __instance.WindowSystem.gameObject.activeSelf)
        {
            _initialized = true;
            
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
                StartMenu.Instance.OpenSettingsWindow();
                PlayerOptions.Instance.SetSection(_sectionButtonIndex);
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
            if (text != null) text.text = "MODS";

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
            settingsTabButton.OnClickUp.RemoveAllListeners();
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
    
    static void CreateModList(IReadOnlyList<ModInfo> mods)
    {
        Transform items = _settingsSectionObj.transform.GetChild(0);
        RectTransform panelRect = items.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 1);
        panelRect.anchorMax = new Vector2(0.5f, 1);
        panelRect.pivot = new Vector2(0.5f, 1);
        panelRect.anchoredPosition = Vector2.zero;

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
            titleText.fontSize = 28;
            titleText.color = Color.yellow;
            titleText.alignment = TextAlignmentOptions.Center;

            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.sizeDelta = new Vector2(600, -1);
            var titleLayout = titleObj.AddComponent<LayoutElement>();
            titleLayout.preferredWidth = 600;
            titleLayout.minHeight = 40;
            titleObj.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject modContent = new GameObject(mod.Name + " content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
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
            modLayout.spacing = 10;
            
            var modFitter = modContent.GetComponent<ContentSizeFitter>();
            modFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            modContent.SetActive(false);

            GameObject button = new GameObject("Background", typeof(Rect));
            button.transform.SetParent(titleObj.transform, false);
            button.transform.localPosition = Vector3.zero;
            button.transform.localScale = Vector3.one;
            button.transform.localRotation = Quaternion.identity;
            button.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 55f);
            button.GetComponent<Rect>().color = new Color(0.9451f, 0.9451f, 0.9451f, 0.0f);
            DefaultButton defaultButton = button.AddComponent<DefaultButton>();
            defaultButton.mainGraphic = button.GetComponent<Rect>();
            defaultButton.secondaryGraphic = titleText;
            defaultButton.SetHoverColor(new Color(0.9451f, 0.9451f, 0.9451f, 0.5f));
            defaultButton.OnClickUp = new UnityEvent();
            defaultButton.OnClickUp.AddListener(() => 
            {
                modContent.SetActive(!modContent.activeSelf);
            });

            string configPath = Path.Combine(Paths.ConfigPath, mod.Name + ".cfg");
            if (File.Exists(configPath))
            {
                var parsed = ParseModConfig(configPath);

                foreach (var section in parsed)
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
                    layoutElem.minHeight = 30;
                    sectionLabel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                    foreach (var entry in section.Value)
                    {
                        GameObject entryObj = new GameObject("Entry");
                        entryObj.transform.SetParent(modContent.transform, false);

                        GameObject entryLeftObj = new GameObject("Entry Left", typeof(TextMeshProUGUI));
                        entryLeftObj.transform.SetParent(entryObj.transform, false);
                        var entryLeftText = entryLeftObj.GetComponent<TextMeshProUGUI>();
                        entryLeftText.text = entry.Substring(0, entry.LastIndexOf('=') - 1);
                        entryLeftText.fontSize = 18;
                        entryLeftText.color = Color.white;

                        GameObject entryRightObj = new GameObject("Entry Right");
                        entryRightObj.transform.SetParent(entryObj.transform, false);

                        GameObject valueObj = new GameObject("Value", typeof(RectTransform)/*, typeof(Image), typeof(TMP_InputField)*/);
                        valueObj.transform.SetParent(entryRightObj.transform, false);
                        //var bgImage = inputGO.GetComponent<Image>();
                        //bgImage.color = new Color(0f, 0f, 0f, 0.5f);

                        //var inputField = inputGO.GetComponent<TMP_InputField>();
                        //inputField.interactable = true;
                        //inputField.lineType = TMP_InputField.LineType.SingleLine;

                        GameObject textArea = new GameObject("Text Area", typeof(RectTransform)/*, typeof(RectMask2D)*/);
                        textArea.transform.SetParent(valueObj.transform, false);

                        //GameObject placeholderGO = new GameObject("Placeholder", typeof(TextMeshProUGUI));
                        //placeholderGO.transform.SetParent(textArea.transform, false);
                        //var placeholderText = placeholderGO.GetComponent<TextMeshProUGUI>();
                        //placeholderText.text = "Enter value...";
                        //placeholderText.fontSize = 18;
                        //placeholderText.color = new Color(1, 1, 1, 0.5f);

                        GameObject textObj = new GameObject("Text", typeof(TextMeshProUGUI));
                        textObj.transform.SetParent(textArea.transform, false);
                        var text = textObj.GetComponent<TextMeshProUGUI>();
                        text.text = entry.Substring(entry.LastIndexOf('=') + 2);
                        text.fontSize = 18;
                        text.color = Color.white;

                        //inputField.textViewport = textArea.GetComponent<RectTransform>();
                        //inputField.textComponent = textComponent;
                        //inputField.placeholder = placeholderText;

                        //inputField.text = textComponent.text;

                        //inputField.onValueChanged.AddListener(newValue =>
                        //{
                        //    Plugin.Logger.LogInfo($"New value: {newValue}");
                        //});

                        var entryLayoutElem = entryObj.AddComponent<LayoutElement>();
                        entryLayoutElem.preferredWidth = 400;
                        entryLayoutElem.minHeight = 36;

                        var entrySizeFitter = entryObj.AddComponent<ContentSizeFitter>();
                        entrySizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                        entrySizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

                        //inputGO.GetComponent<Image>().raycastTarget = true;
                        //textComponent.raycastTarget = true;
                        //placeholderText.raycastTarget = true;

                        entryRightObj.transform.localPosition = new Vector3((entryLeftText.text.Length + 100f), 0f, 0f);
                        entryLeftObj.transform.localPosition = new Vector3(-(entryLeftText.text.Length + 100f), 0f, 0f);
                    }
                }
            }
            else
            {
                GameObject noConfigObj = new GameObject("NoConfig", typeof(TextMeshProUGUI));
                noConfigObj.transform.SetParent(modContent.transform, false);

                var noConfigText = noConfigObj.GetComponent<TextMeshProUGUI>();
                noConfigText.text = "(No config found)";
                noConfigText.fontSize = 20;
                noConfigText.color = Color.gray;

                var layoutElem = noConfigObj.AddComponent<LayoutElement>();
                layoutElem.preferredWidth = 600;
                layoutElem.preferredHeight = -1;
                layoutElem.minHeight = 30;
                noConfigObj.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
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