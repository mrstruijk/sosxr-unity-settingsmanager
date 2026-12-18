using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using SOSXR.SettingsManager;
using SOSXR.SettingsManager.UI;

const string Root = "Assets/_SOSXR/sosxr-unity-settingsmanager/Samples/Samples";
const string SettingsDir = Root + "/Settings";
const string ScenePath = Root + "/Sample_Scene_SettingsManager.unity";
const string ActionsPath = Root + "/SampleInputActions.inputactions";

AssetDatabase.Refresh();
AssetDatabase.ImportAsset(ActionsPath, ImportAssetOptions.ForceUpdate);

if (!AssetDatabase.IsValidFolder(SettingsDir))
{
    AssetDatabase.CreateFolder(Root, "Settings");
}

var log = new System.Text.StringBuilder();

// ---------- helpers ----------
void Set(UnityEngine.Object target, string property, object value)
{
    var so = new SerializedObject(target);
    var p = so.FindProperty(property);

    if (p == null)
    {
        throw new Exception($"No property {property} on {target.GetType().Name}");
    }

    switch (value)
    {
        case string s: p.stringValue = s; break;
        case float f: p.floatValue = f; break;
        case int i: p.intValue = i; break;
        case bool b: p.boolValue = b; break;
        case UnityEngine.Object o: p.objectReferenceValue = o; break;
        case string[] arr:
            p.arraySize = arr.Length;
            for (var k = 0; k < arr.Length; k++) p.GetArrayElementAtIndex(k).stringValue = arr[k];
            break;
        case UnityEngine.Object[] objs:
            p.arraySize = objs.Length;
            for (var k = 0; k < objs.Length; k++) p.GetArrayElementAtIndex(k).objectReferenceValue = objs[k];
            break;
        default: throw new Exception($"Unsupported value for {property}");
    }

    so.ApplyModifiedPropertiesWithoutUndo();
}

T MakeAsset<T>(string fileName) where T : ScriptableObject
{
    var path = $"{SettingsDir}/{fileName}.asset";
    var asset = AssetDatabase.LoadAssetAtPath<T>(path);

    if (asset == null)
    {
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
    }

    return asset;
}

// ---------- assets ----------
var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
var jumpRef = AssetDatabase.LoadAllAssetsAtPath(ActionsPath).OfType<InputActionReference>().First(r => r.action != null && r.action.name == "Jump");

var masterVolume = MakeAsset<AudioListenerVolumeSetting>("MasterVolume");
Set(masterVolume, "m_key", "masterVolume");
Set(masterVolume, "m_displayName", "Master volume");
Set(masterVolume, "m_min", 0f);
Set(masterVolume, "m_max", 1f);
Set(masterVolume, "m_step", 0f);
Set(masterVolume, "m_defaultValue", 1f);

var snapTurn = MakeAsset<FloatSetting>("SnapTurnAngle");
Set(snapTurn, "m_key", "snapTurnAngle");
Set(snapTurn, "m_displayName", "Snap turn angle");
Set(snapTurn, "m_min", 15f);
Set(snapTurn, "m_max", 90f);
Set(snapTurn, "m_step", 15f);
Set(snapTurn, "m_defaultValue", 45f);

var quality = MakeAsset<QualityLevelSetting>("QualityLevel");
Set(quality, "m_key", "qualityLevel");
Set(quality, "m_displayName", "Quality");

AssetDatabase.DeleteAsset(SettingsDir + "/Difficulty.asset");

AudioVolumeTag MakeTag(string tagName, float defaultValue = 1f, AudioVolumeTag group = null)
{
    var tag = MakeAsset<AudioVolumeTag>("Tag_" + tagName);
    Set(tag, "m_key", "volume." + tagName.ToLowerInvariant());
    Set(tag, "m_displayName", tagName);
    Set(tag, "m_min", 0f);
    Set(tag, "m_max", 1f);
    Set(tag, "m_step", 0f);
    Set(tag, "m_defaultValue", defaultValue);
    Set(tag, "m_group", group);

    return tag;
}

var musicTag = MakeTag("Music", 0.8f);
var uiTag = MakeTag("UI");
var voiceTag = MakeTag("Voice");
var barryTag = MakeTag("Barry", 1f, voiceTag);
var avasaralaTag = MakeTag("Avasarala", 1f, voiceTag);

var vignette = MakeAsset<BoolSetting>("ComfortVignette");
Set(vignette, "m_key", "comfortVignette");
Set(vignette, "m_displayName", "Comfort vignette");
Set(vignette, "m_defaultValue", true);

var keyBindings = MakeAsset<KeyBindingsSetting>("KeyBindings");
Set(keyBindings, "m_key", "keyBindings");
Set(keyBindings, "m_displayName", "Key bindings");
Set(keyBindings, "m_actions", actions);

var collection = MakeAsset<SettingsCollection>("SampleSettings");
Set(collection, "m_settings", new UnityEngine.Object[] {masterVolume, musicTag, uiTag, voiceTag, barryTag, avasaralaTag, snapTurn, quality, vignette, keyBindings});

AssetDatabase.SaveAssets();

// ---------- scene ----------
var previousActive = SceneManager.GetActiveScene();
var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
SceneManager.SetActiveScene(scene);

var res = new DefaultControls.Resources
{
    standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
    background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
    inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
    knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
    checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
    dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
    mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
};

var tres = new TMP_DefaultControls.Resources
{
    standard = res.standard, background = res.background, inputField = res.inputField,
    knob = res.knob, checkmark = res.checkmark, dropdown = res.dropdown, mask = res.mask
};

var textColor = new Color(0.92f, 0.92f, 0.95f);

GameObject NewUI(string name, Transform parent, params Type[] components)
{
    var go = new GameObject(name, new[] {typeof(RectTransform)}.Concat(components).ToArray());
    go.transform.SetParent(parent, false);

    return go;
}

LayoutElement Layout(GameObject go, float width = -1, float height = -1, float flexibleWidth = -1)
{
    var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
    le.preferredWidth = width;
    le.preferredHeight = height;
    le.flexibleWidth = flexibleWidth;

    return le;
}

TextMeshProUGUI Label(Transform parent, string text, float size, TextAlignmentOptions align, float width = -1, float flexibleWidth = -1)
{
    var go = NewUI(text.Length > 24 ? text.Substring(0, 24) : text, parent, typeof(TextMeshProUGUI));
    var t = go.GetComponent<TextMeshProUGUI>();
    t.text = text;
    t.fontSize = size;
    t.alignment = align;
    t.color = textColor;
    t.textWrappingMode = TextWrappingModes.NoWrap;
    Layout(go, width, -1, flexibleWidth);

    return t;
}

(GameObject row, TextMeshProUGUI label) Row(Transform parent, string name, float height = 62)
{
    var row = NewUI(name + " Row", parent, typeof(HorizontalLayoutGroup));
    var h = row.GetComponent<HorizontalLayoutGroup>();
    h.spacing = 20;
    h.childAlignment = TextAnchor.MiddleLeft;
    h.childControlWidth = true;
    h.childControlHeight = true;
    h.childForceExpandWidth = false;
    h.childForceExpandHeight = false;
    Layout(row, -1, height);
    var label = Label(row.transform, name, 34, TextAlignmentOptions.MidlineLeft, 340);

    return (row, label);
}

Button Btn(Transform parent, string text, float width, float height = 64)
{
    var go = TMP_DefaultControls.CreateButton(tres);
    go.transform.SetParent(parent, false);
    go.name = text + " Button";
    var t = go.GetComponentInChildren<TextMeshProUGUI>();
    t.text = text;
    t.fontSize = 30;
    Layout(go, width, height);

    return go.GetComponent<Button>();
}

TextMeshProUGUI ValueText(Transform parent, float width)
{
    var t = Label(parent, "–", 32, TextAlignmentOptions.Center, width);
    t.gameObject.name = "Value";

    return t;
}

// Camera (desktop testing; replace with your XR Origin on Quest)
var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
cameraGo.tag = "MainCamera";
cameraGo.transform.position = new Vector3(0f, 1.6f, 0f);
var cam = cameraGo.GetComponent<Camera>();
cam.clearFlags = CameraClearFlags.SolidColor;
cam.backgroundColor = new Color(0.18f, 0.2f, 0.24f);
cam.nearClipPlane = 0.05f;

var lightGo = new GameObject("Directional Light", typeof(Light));
lightGo.GetComponent<Light>().type = LightType.Directional;
lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

// Audio sources, each tagged. Barry and Avasarala are also Voice.
var audioRoot = new GameObject("Audio Sources").transform;

SOSXR.SettingsManager.Samples.SampleBeeper Source(string sourceName, float frequency, float duration, float baseVolume, params AudioVolumeTag[] tags)
{
    var go = new GameObject(sourceName, typeof(AudioSource));
    go.transform.SetParent(audioRoot, false);
    var audio = go.GetComponent<AudioSource>();
    audio.playOnAwake = false;
    audio.spatialBlend = 0f;
    var tagged = go.AddComponent<TaggedAudioSource>();
    Set(tagged, "m_baseVolume", baseVolume);
    Set(tagged, "m_tags", tags.Cast<UnityEngine.Object>().ToArray());
    var beeper = go.AddComponent<SOSXR.SettingsManager.Samples.SampleBeeper>();
    Set(beeper, "m_frequency", frequency);
    Set(beeper, "m_duration", duration);

    return beeper;
}

var musicBeeper = Source("Music", 220f, 1.2f, 0.7f, musicTag);
var uiBeeper = Source("UI Click", 1200f, 0.08f, 1f, uiTag);
var barryBeeper = Source("Barry", 330f, 0.4f, 1f, barryTag);
var avasaralaBeeper = Source("Avasarala", 520f, 0.4f, 1f, avasaralaTag);

// Settings controller
var controllerGo = new GameObject("Settings Controller", typeof(SettingsController));
Set(controllerGo.GetComponent<SettingsController>(), "m_settings", collection);
Set(controllerGo.GetComponent<SettingsController>(), "m_logSaves", true);

// Event system: XRI module when available (handles XR rays and the mouse), else Input System module
var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
var xrModule = Type.GetType("UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule, Unity.XR.Interaction.Toolkit");

if (xrModule != null)
{
    eventSystemGo.AddComponent(xrModule);
}
else
{
    eventSystemGo.AddComponent<InputSystemUIInputModule>();
}

// World-space canvas
var canvasGo = new GameObject("Settings Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
var canvas = canvasGo.GetComponent<Canvas>();
canvas.renderMode = RenderMode.WorldSpace;
canvas.worldCamera = cam;
canvasGo.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 4;
var trackedRaycaster = Type.GetType("UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster, Unity.XR.Interaction.Toolkit");

if (trackedRaycaster != null)
{
    canvasGo.AddComponent(trackedRaycaster);
}

var canvasRect = canvasGo.GetComponent<RectTransform>();
canvasRect.sizeDelta = new Vector2(1100, 1120);
canvasGo.transform.position = new Vector3(0f, 1.55f, 1.6f);
canvasGo.transform.localScale = Vector3.one * 0.001f;

var panel = NewUI("Panel", canvasGo.transform, typeof(Image), typeof(VerticalLayoutGroup));
var panelRect = panel.GetComponent<RectTransform>();
panelRect.anchorMin = Vector2.zero;
panelRect.anchorMax = Vector2.one;
panelRect.offsetMin = Vector2.zero;
panelRect.offsetMax = Vector2.zero;
var panelImage = panel.GetComponent<Image>();
panelImage.sprite = res.background;
panelImage.type = Image.Type.Sliced;
panelImage.color = new Color(0.1f, 0.11f, 0.14f, 0.96f);
var v = panel.GetComponent<VerticalLayoutGroup>();
v.padding = new RectOffset(48, 48, 40, 40);
v.spacing = 10;
v.childControlWidth = true;
v.childControlHeight = true;
v.childForceExpandWidth = true;
v.childForceExpandHeight = false;

var title = Label(panel.transform, "Settings", 52, TextAlignmentOptions.MidlineLeft);
title.fontStyle = FontStyles.Bold;
Layout(title.gameObject, -1, 80);

// Volume rows: one slider per tag, with a Test button that plays the tagged sources.
void VolumeRow(FloatSetting setting, params SOSXR.SettingsManager.Samples.SampleBeeper[] beepers)
{
    var (row, label) = Row(panel.transform, setting.DisplayName);
    var slider = DefaultControls.CreateSlider(res);
    slider.transform.SetParent(row.transform, false);
    Layout(slider, -1, 36, 1);
    var value = ValueText(row.transform, 100);
    var test = Btn(row.transform, "Test", 110, 54);

    foreach (var beeper in beepers)
    {
        UnityEventTools.AddPersistentListener(test.onClick, beeper.Beep);
    }

    var b = row.AddComponent<SliderSettingBinding>();
    Set(b, "m_setting", setting);
    Set(b, "m_slider", slider.GetComponent<Slider>());
    Set(b, "m_valueLabel", value);
    Set(b, "m_showAsPercentage", true);

    if (setting is not AudioVolumeTag tag)
    {
        Set(b, "m_nameLabel", label);

        return;
    }

    // Tag rows: name, group status, indent and Follow button all come from the tag's Group.
    Layout(row, -1, 76);
    label.fontSize = 32;
    var follow = Btn(row.transform, "Follow", 120, 54);
    follow.transform.SetSiblingIndex(test.transform.GetSiblingIndex());
    var tagRow = row.AddComponent<AudioVolumeTagRow>();
    Set(tagRow, "m_tag", tag);
    Set(tagRow, "m_layoutGroup", row.GetComponent<HorizontalLayoutGroup>());
    Set(tagRow, "m_nameLabel", label);
    Set(tagRow, "m_followGroupButton", follow);
}

VolumeRow(masterVolume, musicBeeper, uiBeeper, barryBeeper, avasaralaBeeper);
VolumeRow(musicTag, musicBeeper);
VolumeRow(uiTag, uiBeeper);
VolumeRow(voiceTag, barryBeeper, avasaralaBeeper);
VolumeRow(barryTag, barryBeeper);
VolumeRow(avasaralaTag, avasaralaBeeper);
panel.AddComponent<AudioVolumeTagRowSorter>();

// Snap turn angle (plain FloatSetting with a step)
{
    var (row, label) = Row(panel.transform, "Snap turn angle");
    var slider = DefaultControls.CreateSlider(res);
    slider.transform.SetParent(row.transform, false);
    Layout(slider, -1, 36, 1);
    var value = ValueText(row.transform, 100);
    Layout(NewUI("Spacer", row.transform), 110, 10);
    var b = row.AddComponent<SliderSettingBinding>();
    Set(b, "m_setting", snapTurn);
    Set(b, "m_nameLabel", label);
    Set(b, "m_slider", slider.GetComponent<Slider>());
    Set(b, "m_valueLabel", value);
    Set(b, "m_showAsPercentage", false);
    Set(b, "m_valueFormat", "0°");
}

// Quality (stepper, VR-friendly)
{
    var (row, label) = Row(panel.transform, "Quality");
    var prev = Btn(row.transform, "<", 90);
    var value = ValueText(row.transform, -1);
    Layout(value.gameObject, -1, -1, 1);
    var next = Btn(row.transform, ">", 90);
    var b = row.AddComponent<ChoiceStepperBinding>();
    Set(b, "m_setting", quality);
    Set(b, "m_nameLabel", label);
    Set(b, "m_previousButton", prev);
    Set(b, "m_nextButton", next);
    Set(b, "m_valueLabel", value);
}

// Comfort vignette (toggle)
{
    var (row, label) = Row(panel.transform, "Comfort vignette");
    var toggleGo = DefaultControls.CreateToggle(res);
    toggleGo.transform.SetParent(row.transform, false);
    UnityEngine.Object.DestroyImmediate(toggleGo.transform.Find("Label").gameObject);
    var bg = toggleGo.transform.Find("Background").GetComponent<RectTransform>();
    bg.sizeDelta = new Vector2(48, 48);
    bg.anchoredPosition = new Vector2(24, -24);
    toggleGo.transform.Find("Background/Checkmark").GetComponent<RectTransform>().sizeDelta = new Vector2(48, 48);
    Layout(toggleGo, 60, 48);
    var b = row.AddComponent<ToggleSettingBinding>();
    Set(b, "m_setting", vignette);
    Set(b, "m_nameLabel", label);
    Set(b, "m_toggle", toggleGo.GetComponent<Toggle>());
}

// Rebind rows
void RebindRow(string name, int bindingIndex)
{
    var (row, _) = Row(panel.transform, name);
    var rebind = Btn(row.transform, "–", -1);
    Layout(rebind.gameObject, -1, 64, 1);
    var reset = Btn(row.transform, "Reset", 140);
    var b = row.AddComponent<RebindButton>();
    Set(b, "m_bindings", keyBindings);
    Set(b, "m_action", jumpRef);
    Set(b, "m_bindingIndex", bindingIndex);
    Set(b, "m_rebindButton", rebind);
    Set(b, "m_resetButton", reset);
    Set(b, "m_bindingLabel", rebind.GetComponentInChildren<TextMeshProUGUI>());

    // LED that flashes when this binding fires the action.
    var led = NewUI("LED", row.transform, typeof(Image));
    var ledImage = led.GetComponent<Image>();
    ledImage.sprite = res.knob;
    ledImage.raycastTarget = false;
    Layout(led, 32, 32);
    var ledComponent = led.AddComponent<SOSXR.SettingsManager.Samples.SampleActionLed>();
    UnityEventTools.AddPersistentListener(b.OnBindingPerformed, ledComponent.Flash);
    EditorUtility.SetDirty(b);
}

RebindRow("Jump (keyboard)", 0);
RebindRow("Jump (controller)", 1);

// Divider
var divider = NewUI("Divider", panel.transform, typeof(Image));
divider.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f);
Layout(divider, -1, 2);

// Listener demos: UnityEvents wired in the Inspector
var listenersGo = NewUI("Listener Demos", panel.transform, typeof(VerticalLayoutGroup));
var lv = listenersGo.GetComponent<VerticalLayoutGroup>();
lv.childControlWidth = true;
lv.childControlHeight = true;
lv.childForceExpandHeight = false;
lv.spacing = 6;

var heading = Label(listenersGo.transform, "Listeners (UnityEvents, wired in the Inspector):", 26, TextAlignmentOptions.MidlineLeft);
heading.color = new Color(0.65f, 0.7f, 0.8f);
Layout(heading.gameObject, -1, 40);

var vignetteText = Label(listenersGo.transform, "● Comfort vignette is on", 28, TextAlignmentOptions.MidlineLeft);
vignetteText.gameObject.name = "Vignette Indicator";
vignetteText.color = new Color(0.55f, 0.9f, 0.6f);
Layout(vignetteText.gameObject, -1, 40);
// The listener sits on the parent, because it must stay enabled while it turns the indicator off.
var vignetteListener = listenersGo.AddComponent<BoolSettingListener>();
Set(vignetteListener, "m_setting", vignette);
UnityEventTools.AddPersistentListener(vignetteListener.OnValueChanged, vignetteText.gameObject.SetActive);

EditorUtility.SetDirty(vignetteListener);

// Footer
var footer = NewUI("Footer", panel.transform, typeof(HorizontalLayoutGroup));
var fh = footer.GetComponent<HorizontalLayoutGroup>();
fh.childControlWidth = true;
fh.childControlHeight = true;
fh.childForceExpandWidth = false;
fh.childForceExpandHeight = false;
fh.childAlignment = TextAnchor.MiddleLeft;
fh.spacing = 20;
Layout(footer, -1, 72);
var resetAll = Btn(footer.transform, "Reset all to defaults", 380);
var resetComponent = resetAll.gameObject.AddComponent<ResetSettingsButton>();
Set(resetComponent, "m_collection", collection);
var note = Label(footer.transform, "Changes save automatically.", 26, TextAlignmentOptions.MidlineRight, -1, 1);
note.color = new Color(0.65f, 0.7f, 0.8f);

EditorSceneManager.MarkSceneDirty(scene);
var saved = EditorSceneManager.SaveScene(scene, ScenePath);
SceneManager.SetActiveScene(previousActive);
EditorSceneManager.CloseScene(scene, true);
AssetDatabase.Refresh();

return $"saved scene: {saved}; settings: {collection.Settings.Count}; xri: {xrModule != null}; jumpRef: {jumpRef.name}";
