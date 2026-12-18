// Restyles the sample panel for Meta Quest: Leiden University header with the logo, two columns with sections
// (Sound | Comfort, Controls), large type, ghost and filled buttons on generated sprites, Maple Mono NF + Nerd Font icons.
// Idempotent: run after BuildSample.cs, or again on the styled scene. Run with:
//   unity command script eval --file <this file> --project-path <project>
// The Tools~ folder is ignored by Unity, so these top-level statements are never compiled into the project.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SOSXR.SettingsManager;
using SOSXR.SettingsManager.UI;
using SOSXR.SettingsManager.Samples;

const string Root = "Assets/_SOSXR/sosxr-unity-settingsmanager/Samples/Samples/";
const string SpriteDir = Root + "Sprites/";
const string LogoSource = "Assets/_SOSXR/sosxr-unity-editorspice/Media/Universiteit Leiden Logos/Leiden_LU_seal_alpha_whited_named_horizontal.png";
var log = new List<string>();

// ---------- colours: Leiden house style tokens only ----------
Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
Color A(Color c, float a) => new(c.r, c.g, c.b, a);
var ulBlue = Hex("#001158");   // panel ground; text on white
var blue30 = Hex("#B2B8CD");   // secondary text on ul-blue, rules, slider track, unlit LED. Never behind text.
var white = Color.white;       // primary text on ul-blue, header band, value fields, primary button, slider fill

// ---------- generated sprites (anti-aliased, 4x supersampled into the texture) ----------
if (!AssetDatabase.IsValidFolder(Root + "Sprites")) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Sprites");

// Signed distance to a rounded box centred in a size x size square.
float RoundedBox(float x, float y, float size, float radius)
{
    var h = size / 2f;
    var qx = Mathf.Abs(x - h) - (h - radius);
    var qy = Mathf.Abs(y - h) - (h - radius);
    var outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
    return outside + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
}

Sprite MakeSprite(string file, int size, float radius, float ring, int border, float ppu)
{
    var path = SpriteDir + file;
    var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
    var px = new Color32[size * size];
    for (var y = 0; y < size; y++)
    for (var x = 0; x < size; x++)
    {
        var cover = 0f;
        for (var sy = 0; sy < 4; sy++)
        for (var sx = 0; sx < 4; sx++)
        {
            var d = RoundedBox(x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f, size, radius);
            var inside = d <= 0 && (ring <= 0 || d > -ring);
            if (inside) cover += 1f / 16f;
        }
        px[y * size + x] = new Color32(255, 255, 255, (byte) Mathf.RoundToInt(cover * 255));
    }
    tex.SetPixels32(px);
    File.WriteAllBytes(path, tex.EncodeToPNG());
    Object.DestroyImmediate(tex);
    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    var importer = (TextureImporter) AssetImporter.GetAtPath(path);
    importer.textureType = TextureImporterType.Sprite;
    importer.spriteImportMode = SpriteImportMode.Single;
    importer.spritePixelsPerUnit = ppu;
    importer.spriteBorder = new Vector4(border, border, border, border);
    importer.mipmapEnabled = false;
    importer.alphaIsTransparency = true;
    importer.textureCompression = TextureImporterCompression.Uncompressed;
    importer.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}

// 4x density: 1 canvas unit = 4 texels. House style: 4 px radius on buttons and fields.
var rounded = MakeSprite("Rounded.png", 64, 16, 0, 24, 400);
var outline = MakeSprite("RoundedOutline.png", 64, 16, 12, 24, 400); // 3 canvas units wide
var circle = MakeSprite("Circle.png", 128, 64, 0, 0, 100);

// Logo: the official positive version (ul-blue on white), cropped to its artwork. Mipmapped, because a world-space
// canvas shows it smaller than its texture and would shimmer without them.
Sprite MakeLogo()
{
    var path = SpriteDir + "UniversiteitLeiden_Logo.png";
    var src = new Texture2D(2, 2);
    src.LoadImage(File.ReadAllBytes(LogoSource));
    int minX = src.width, minY = src.height, maxX = 0, maxY = 0;
    var pixels = src.GetPixels32();
    for (var y = 0; y < src.height; y++)
    for (var x = 0; x < src.width; x++)
    {
        var p = pixels[y * src.width + x];
        // Artwork = visible and not white.
        if (p.a > 16 && (p.r < 230 || p.g < 230 || p.b < 230))
        {
            minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
            minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
        }
    }
    const int pad = 4;
    minX = Mathf.Max(0, minX - pad); minY = Mathf.Max(0, minY - pad);
    maxX = Mathf.Min(src.width - 1, maxX + pad); maxY = Mathf.Min(src.height - 1, maxY + pad);
    var w = maxX - minX + 1;
    var h = maxY - minY + 1;
    var crop = new Texture2D(w, h, TextureFormat.RGBA32, false);
    crop.SetPixels(src.GetPixels(minX, minY, w, h));
    File.WriteAllBytes(path, crop.EncodeToPNG());
    Object.DestroyImmediate(src);
    Object.DestroyImmediate(crop);
    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    var importer = (TextureImporter) AssetImporter.GetAtPath(path);
    importer.textureType = TextureImporterType.Sprite;
    importer.spriteImportMode = SpriteImportMode.Single;
    importer.mipmapEnabled = true;
    importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
    importer.alphaIsTransparency = true;
    importer.filterMode = FilterMode.Trilinear;
    importer.anisoLevel = 4;
    importer.maxTextureSize = 2048;
    importer.textureCompression = TextureImporterCompression.Uncompressed;
    importer.SaveAndReimport();
    log.Add($"logo {w}x{h}");
    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
}
var logo = MakeLogo();

// ---------- font: slightly heavier face so thin monospace strokes survive headset distance ----------
var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Fonts/MapleMono-NF-Regular SDF.asset");
var matPath = Root + "Fonts/MapleMono-NF-Regular SDF Quest.mat";
var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
if (mat == null)
{
    mat = new Material(font.material) {name = "MapleMono-NF-Regular SDF Quest"};
    AssetDatabase.CreateAsset(mat, matPath);
}
mat.CopyPropertiesFromMaterial(font.material);
mat.SetFloat("_FaceDilate", 0.18f);
EditorUtility.SetDirty(mat);

// ---------- text font: Vestula, the Universiteit Leiden typeface. Maple Mono NF stays as the icon font. ----------
// Vestula is licensed to Leiden (all rights reserved). Its folder is git-ignored: local use only. When the files are
// missing, this script styles all text with Maple Mono NF instead.
TMP_FontAsset VestulaAsset(string ttf, string assetName)
{
    var dir = Root + "Fonts/Vestula/";
    var path = dir + assetName + ".asset";
    var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
    if (existing != null) return existing;
    AssetDatabase.ImportAsset(dir + ttf);
    var source = AssetDatabase.LoadAssetAtPath<Font>(dir + ttf);
    if (source == null) { log.Add("no " + ttf); return null; }
    var fa = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
        AtlasPopulationMode.Dynamic, true);
    fa.name = assetName;
    AssetDatabase.CreateAsset(fa, path);
    fa.atlasTextures[0].name = assetName + " Atlas";
    AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
    fa.material.name = assetName + " Material";
    AssetDatabase.AddObjectToAsset(fa.material, fa);
    return fa;
}

var vestula = VestulaAsset("vestula-regular.ttf", "Vestula-Regular SDF");
var vestulaSemibold = VestulaAsset("vestula-semibold.ttf", "Vestula-Semibold SDF");
var textFont = vestula != null ? vestula : font;
var textMat = mat;
if (vestula != null)
{
    foreach (var fa in new[] {vestula, vestulaSemibold})
    {
        var fso = new SerializedObject(fa);
        fso.FindProperty("m_ClearDynamicDataOnBuild").boolValue = true;
        fso.ApplyModifiedPropertiesWithoutUndo();
        fa.fallbackFontAssetTable = new List<TMP_FontAsset> {font}; // icons (U+F0000+) come from Maple Mono NF
        EditorUtility.SetDirty(fa);
    }
    // Bold (and <b>) uses the real semibold cut, not a synthesised one.
    var weights = vestula.fontWeightTable; // the live array: element edits stick
    weights[6].regularTypeface = vestulaSemibold;
    weights[7].regularTypeface = vestulaSemibold;
    vestula.boldStyle = 0; // no extra synthetic weight on top of the semibold
    textMat = vestula.material;
    textMat.SetFloat("_FaceDilate", 0.08f); // a touch heavier for headset distance
    EditorUtility.SetDirty(vestula);
    EditorUtility.SetDirty(textMat);
}
// Headings and the title use Vestula (when present); body text uses Merriweather below.
var headFont = textFont;
var headMat = textMat;

// ---------- body font: Merriweather Sans (SIL OFL 1.1, ships with the sample) ----------
// The file is a variable font whose default instance is Light, too thin for a headset. FreeType's named instances
// (faceIndex = instance << 16) give the real Regular and Bold (Merriweather Sans: 2 and 3; Merriweather serif: 2 and 5). The atlases are filled here with ASCII and
// Latin-1 and set to Static, so builds need no font file at runtime.
TMP_FontAsset MerriweatherAsset(string ttf, int instance, string assetName)
{
    const string dir = Root + "Fonts/Merriweather/";
    var path = dir + assetName + ".asset";
    var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
    if (existing != null) return existing;
    var file = Path.GetFullPath(dir + ttf);
    if (!File.Exists(file)) { log.Add("no Merriweather"); return null; }
    var fa = TMP_FontAsset.CreateFontAsset(file, instance << 16, 90, 9,
        UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
    fa.name = assetName;
    fa.isMultiAtlasTexturesEnabled = true;
    var chars = new System.Text.StringBuilder();
    for (var c = 32; c < 127; c++) chars.Append((char) c);
    for (var c = 160; c < 256; c++) chars.Append((char) c);
    chars.Append("–—‘’“”…•€");
    fa.TryAddCharacters(chars.ToString(), out var missing);
    if (!string.IsNullOrEmpty(missing)) log.Add(assetName + " missing " + missing.Length);
    fa.atlasPopulationMode = AtlasPopulationMode.Static;
    AssetDatabase.CreateAsset(fa, path);
    for (var i = 0; i < fa.atlasTextures.Length; i++)
    {
        fa.atlasTextures[i].name = assetName + " Atlas " + i;
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa);
    }
    fa.material.name = assetName + " Material";
    AssetDatabase.AddObjectToAsset(fa.material, fa);
    log.Add($"{assetName}: {fa.characterTable.Count} chars, {fa.atlasTextures.Length} atlas");
    return fa;
}

var merriweather = MerriweatherAsset("MerriweatherSans[wght].ttf", 2, "MerriweatherSans-Regular SDF");
var merriweatherBold = MerriweatherAsset("MerriweatherSans[wght].ttf", 3, "MerriweatherSans-Bold SDF");
if (merriweather != null)
{
    foreach (var fa in new[] {merriweather, merriweatherBold})
    {
        fa.fallbackFontAssetTable = new List<TMP_FontAsset> {font}; // icons come from Maple Mono NF
        EditorUtility.SetDirty(fa);
    }
    var w = merriweather.fontWeightTable;
    w[7].regularTypeface = merriweatherBold; // Bold and <b> use the real Bold instance
    merriweather.boldStyle = 0;
    textFont = merriweather;
    textMat = merriweather.material;
    textMat.SetFloat("_FaceDilate", 0f);
    EditorUtility.SetDirty(merriweather);
    EditorUtility.SetDirty(textMat);
    if (vestula == null) { headFont = merriweather; headMat = textMat; }
}

// ---------- scene ----------
var scene = EditorSceneManager.OpenScene(Root + "Sample_Scene_SettingsManager.unity", OpenSceneMode.Single);
var canvas = Object.FindAnyObjectByType<Canvas>();
var panel = canvas.transform.Find("Panel");

string Icon(int code) => char.ConvertFromUtf32(code);
const int Cog = 0xF0493, Volume = 0xF057E, Music = 0xF075A, Click = 0xF0CFD, GroupIcon = 0xF0849, Voice = 0xF05CB,
          Play = 0xF040A, Link = 0xF0339, Restore = 0xF099B, Keyboard = 0xF030C, Gamepad = 0xF0297, Rotate = 0xF0467,
          Tune = 0xF062E, Eye = 0xF0208, Left = 0xF0141, Right = 0xF0142, Save = 0xF0193;

// ---- helpers ----
Transform Child(Transform parent, string name, params System.Type[] components)
{
    var t = parent.Find(name);
    if (t == null)
    {
        var go = new GameObject(name, new[] {typeof(RectTransform)}.Concat(components).ToArray());
        go.transform.SetParent(parent, false);
        t = go.transform;
    }
    foreach (var c in components)
        if (t.GetComponent(c) == null) t.gameObject.AddComponent(c);
    return t;
}

LayoutElement LE(Component c, float w = -1, float h = -1, float flexW = -1, float flexH = -1)
{
    var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
    le.preferredWidth = w; le.preferredHeight = h; le.flexibleWidth = flexW; le.flexibleHeight = flexH;
    le.minWidth = -1; le.minHeight = -1;
    return le;
}

T Group<T>(Transform t, float spacing, RectOffset padding, TextAnchor align) where T : HorizontalOrVerticalLayoutGroup
{
    // Only one LayoutGroup per GameObject: swap the other kind out first.
    foreach (var other in t.GetComponents<LayoutGroup>())
        if (!(other is T)) Object.DestroyImmediate(other);
    var g = t.GetComponent<T>() ?? t.gameObject.AddComponent<T>();
    g.spacing = spacing; g.padding = padding; g.childAlignment = align;
    g.childControlWidth = true; g.childControlHeight = true;
    g.childForceExpandWidth = false; if (g is VerticalLayoutGroup) g.childForceExpandWidth = true; g.childForceExpandHeight = false;
    return g;
}

void Style(TMP_Text t, float size, Color color, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
{
    t.font = textFont; t.fontSharedMaterial = textMat;
    t.fontSize = size; t.enableAutoSizing = false;
    t.color = color; t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
    t.alignment = align; t.textWrappingMode = TextWrappingModes.NoWrap;
    t.raycastTarget = false;
}

void SetRect(Transform t, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
{
    var r = (RectTransform) t;
    r.anchorMin = min; r.anchorMax = max; r.offsetMin = offMin; r.offsetMax = offMax;
}

// Buttons. Filled: white with ul-blue text (values and the one primary action). Ghost: white outline and text on
// ul-blue, a white wash on hover/press, faded whole when disabled.
void StyleButton(Button b, string label, bool filled, float width, float textSize = 28)
{
    var img = b.GetComponent<Image>();
    img.sprite = rounded; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1;
    img.color = white;
    var cb = b.colors;
    cb.colorMultiplier = 1; cb.fadeDuration = 0.08f;
    if (filled)
    {
        cb.normalColor = white; cb.selectedColor = white;
        cb.highlightedColor = Color.Lerp(white, blue30, 0.45f);
        cb.pressedColor = blue30;
        cb.disabledColor = A(white, 0.35f);
    }
    else
    {
        cb.normalColor = A(white, 0); cb.selectedColor = A(white, 0);
        cb.highlightedColor = A(white, 0.16f);
        cb.pressedColor = A(white, 0.3f);
        cb.disabledColor = A(white, 0);
    }
    b.colors = cb;

    var ring = b.transform.Find("Outline");
    if (filled && ring != null) Object.DestroyImmediate(ring.gameObject);
    if (!filled)
    {
        ring = Child(b.transform, "Outline", typeof(Image));
        ring.SetSiblingIndex(0);
        SetRect(ring, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var ri = ring.GetComponent<Image>();
        ri.sprite = outline; ri.type = Image.Type.Sliced; ri.color = white; ri.raycastTarget = false;
    }

    if (b.GetComponent<SampleDimWhenDisabled>() == null)
    {
        b.gameObject.AddComponent<CanvasGroup>();
        var dim = b.gameObject.AddComponent<SampleDimWhenDisabled>();
        var so = new SerializedObject(dim);
        so.FindProperty("m_selectable").objectReferenceValue = b;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    var t = b.GetComponentInChildren<TMP_Text>(true);
    Style(t, textSize, filled ? ulBlue : white, true, TextAlignmentOptions.Center);
    t.enableAutoSizing = true; t.fontSizeMax = textSize; t.fontSizeMin = 18;
    t.margin = new Vector4(14, 0, 14, 0);
    if (label != null) t.text = label;
    LE(b, width, 64);
}

TMP_Text RowIcon(Transform parent, int code)
{
    var icon = Child(parent, "Icon", typeof(TextMeshProUGUI));
    icon.SetSiblingIndex(0);
    var t = icon.GetComponent<TextMeshProUGUI>();
    Style(t, 36, white, false, TextAlignmentOptions.Center);
    t.font = font; t.fontSharedMaterial = mat; // icon-only text: Maple Mono NF directly
    t.text = Icon(code);
    LE(icon, 48, 48, 0);
    return t;
}

void StyleSlider(Slider s)
{
    var r = (RectTransform) s.transform;
    LE(s, -1, 40, 1);
    var bg = s.transform.Find("Background");
    SetRect(bg, new Vector2(0, 0.4f), new Vector2(1, 0.6f), Vector2.zero, Vector2.zero);
    var bgi = bg.GetComponent<Image>();
    bgi.sprite = rounded; bgi.type = Image.Type.Sliced; bgi.color = A(blue30, 0.4f);

    // Fill and handle travel between the handle's centres, so 0 and 100 % sit at the track ends.
    var fillArea = s.fillRect.parent;
    SetRect(fillArea, new Vector2(0, 0.4f), new Vector2(1, 0.6f), new Vector2(20, 0), new Vector2(-20, 0));
    s.fillRect.sizeDelta = new Vector2(20, 0);
    s.fillRect.anchoredPosition = new Vector2(-10, 0);
    var fi = s.fillRect.GetComponent<Image>();
    fi.sprite = rounded; fi.type = Image.Type.Sliced; fi.color = white;

    var handleArea = s.handleRect.parent;
    SetRect(handleArea, Vector2.zero, Vector2.one, new Vector2(20, 0), new Vector2(-20, 0));
    s.handleRect.sizeDelta = new Vector2(40, 0);
    var hi = s.handleRect.GetComponent<Image>();
    hi.sprite = circle; hi.type = Image.Type.Simple; hi.color = white; hi.preserveAspect = true;
    var dot = Child(s.handleRect, "Dot", typeof(Image));
    SetRect(dot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-8, -8), new Vector2(8, 8));
    var di = dot.GetComponent<Image>();
    di.sprite = circle; di.color = ulBlue; di.raycastTarget = false;

    var cb = s.colors;
    cb.normalColor = white; cb.selectedColor = white; cb.highlightedColor = Color.Lerp(white, blue30, 0.45f);
    cb.pressedColor = blue30; cb.colorMultiplier = 1;
    s.colors = cb;
}

TMP_Text Heading(Transform column, string name, string text)
{
    var h = Child(column, name, typeof(VerticalLayoutGroup));
    Group<VerticalLayoutGroup>(h, 10, new RectOffset(0, 0, 0, 6), TextAnchor.LowerLeft);
    var label = Child(h, "Text", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
    Style(label, 34, white, true);
    label.font = headFont; label.fontSharedMaterial = headMat;
    label.text = text;
    LE(label, -1, 44);
    var rule = Child(h, "Rule", typeof(Image));
    rule.GetComponent<Image>().color = A(blue30, 0.5f);
    rule.GetComponent<Image>().raycastTarget = false;
    LE(rule, -1, 2);
    return label;
}

// ---------- 1. Structure: Header / Body (Sound column | rule | Comfort+Controls column) / Divider / Footer ----------
var pv = Group<VerticalLayoutGroup>(panel, 0, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
pv.childForceExpandWidth = true;
var panelImage = panel.GetComponent<Image>();
panelImage.sprite = null; panelImage.color = ulBlue; // house style: cards have square corners

// Collect the rows by what they bind, in their current order, before moving anything.
var allRows = canvas.GetComponentsInChildren<HorizontalOrVerticalLayoutGroup>(true).Select(g => g.transform).Distinct().ToList();
var audioRows = new List<Transform>();
var comfortRows = new List<Transform>();
var controlRows = new List<Transform>();
foreach (var row in allRows)
{
    if (row.TryGetComponent(out SliderSettingBinding sb))
    {
        var setting = new SerializedObject(sb).FindProperty("m_setting").objectReferenceValue;
        if (setting is AudioVolumeTag || setting is AudioListenerVolumeSetting) audioRows.Add(row);
        else comfortRows.Add(row);
    }
    else if (row.GetComponent<ChoiceStepperBinding>() || row.GetComponent<ToggleSettingBinding>()) comfortRows.Add(row);
    else if (row.GetComponent<RebindButton>()) controlRows.Add(row);
}
// Stable order: master first, then as the sorter arranges; comfort as built.
audioRows = audioRows.OrderBy(r => r.GetSiblingIndex()).ToList();

var header = Child(panel, "Header", typeof(Image), typeof(HorizontalLayoutGroup));
header.SetSiblingIndex(0);
header.GetComponent<Image>().color = white;
header.GetComponent<Image>().sprite = null;
Group<HorizontalLayoutGroup>(header, 24, new RectOffset(48, 48, 24, 24), TextAnchor.MiddleLeft);
LE(header, -1, 172);
var logoT = Child(header, "Leiden Logo", typeof(Image));
logoT.SetSiblingIndex(0);
var logoImg = logoT.GetComponent<Image>();
logoImg.sprite = logo; logoImg.preserveAspect = true; logoImg.raycastTarget = false; logoImg.color = white;
var logoAspect = logo.rect.width / logo.rect.height;
LE(logoT, 124 * logoAspect, 124, 0);
var headerSpacer = Child(header, "Spacer");
headerSpacer.SetSiblingIndex(1);
LE(headerSpacer, -1, 10, 1);
var title = panel.Find("Settings") ?? header.Find("Settings");
title.SetParent(header, false);
title.SetSiblingIndex(2);
var titleText = title.GetComponent<TMP_Text>();
Style(titleText, 48, ulBlue, true, TextAlignmentOptions.MidlineRight);
titleText.font = headFont; titleText.fontSharedMaterial = headMat;
titleText.text = Icon(Cog) + "<space=0.6em>Settings";
LE(title, -1, -1, 0);

var body = Child(panel, "Body", typeof(HorizontalLayoutGroup));
body.SetSiblingIndex(1);
Group<HorizontalLayoutGroup>(body, 48, new RectOffset(48, 48, 32, 40), TextAnchor.UpperLeft);
var soundCol = Child(body, "Sound Column", typeof(VerticalLayoutGroup));
soundCol.SetSiblingIndex(0);
Group<VerticalLayoutGroup>(soundCol, 14, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
LE(soundCol, 690, -1, 0);
var colRule = Child(body, "Column Rule", typeof(Image));
colRule.SetSiblingIndex(1);
colRule.GetComponent<Image>().color = A(blue30, 0.35f);
colRule.GetComponent<Image>().raycastTarget = false;
LE(colRule, 2, -1, 0, 1);
var rightCol = Child(body, "Comfort and Controls Column", typeof(VerticalLayoutGroup));
rightCol.SetSiblingIndex(2);
Group<VerticalLayoutGroup>(rightCol, 14, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
LE(rightCol, -1, -1, 1);

Heading(soundCol, "Sound Heading", "Sound").transform.parent.SetSiblingIndex(0);
foreach (var r in audioRows) { r.SetParent(soundCol, false); r.SetAsLastSibling(); }

Heading(rightCol, "Comfort Heading", "Comfort").transform.parent.SetSiblingIndex(0);
foreach (var r in comfortRows) { r.SetParent(rightCol, false); r.SetAsLastSibling(); }
var controlsHeading = Heading(rightCol, "Controls Heading", "Controls").transform.parent;
controlsHeading.SetAsLastSibling();
LE(controlsHeading, -1, -1).minHeight = -1;
// Space above the second section: a top padding on its heading.
controlsHeading.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 24, 6);
foreach (var r in controlRows) { r.SetParent(rightCol, false); r.SetAsLastSibling(); }

// The sorter orders the tag rows among their siblings, so it belongs on the column that now holds them.
var oldSorter = panel.GetComponent<AudioVolumeTagRowSorter>();
if (oldSorter != null) Object.DestroyImmediate(oldSorter);
if (soundCol.GetComponent<AudioVolumeTagRowSorter>() == null) soundCol.gameObject.AddComponent<AudioVolumeTagRowSorter>();

var divider = panel.Find("Divider");
divider.SetSiblingIndex(2);
divider.GetComponent<Image>().color = A(blue30, 0.5f);
LE(divider, -1, 2);

var footer = panel.Find("Footer");
footer.SetSiblingIndex(3);
Group<HorizontalLayoutGroup>(footer, 32, new RectOffset(48, 48, 28, 36), TextAnchor.MiddleLeft);
LE(footer, -1, -1);
var demos = panel.Find("Listener Demos") ?? footer.Find("Listener Demos");
demos.SetParent(footer, false);
demos.SetSiblingIndex(1);
Group<HorizontalLayoutGroup>(demos, 12, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
LE(demos, -1, -1, 1);

// ---------- 2. Rows ----------
var iconFor = new Dictionary<string, int>
{
    {"masterVolume", Volume}, {"volume.music", Music}, {"volume.ui", Click}, {"volume.voice", GroupIcon},
    {"volume.barry", Voice}, {"volume.avasarala", Voice}, {"snapTurnAngle", Rotate}, {"qualityLevel", Tune},
    {"comfortVignette", Eye}
};
int IconOf(Object setting)
{
    var key = setting == null ? "" : new SerializedObject(setting).FindProperty("m_key").stringValue;
    return iconFor.TryGetValue(key, out var code) ? code : Tune;
}

// Sound rows: two lines. Line 1 icon, name (+ group status from AudioVolumeTagRow), value. Line 2 slider and buttons,
// lined up under the name. Members get their indent from AudioVolumeTagRow on the row's layout group.
foreach (var row in audioRows)
{
    var binding = row.GetComponent<SliderSettingBinding>();
    var so = new SerializedObject(binding);
    var setting = so.FindProperty("m_setting").objectReferenceValue;
    var tagRow = row.GetComponent<AudioVolumeTagRow>();
    var nameLabel = (TMP_Text) (tagRow != null
        ? new SerializedObject(tagRow).FindProperty("m_nameLabel").objectReferenceValue
        : so.FindProperty("m_nameLabel").objectReferenceValue);
    var value = (TMP_Text) so.FindProperty("m_valueLabel").objectReferenceValue;
    var slider = (Slider) so.FindProperty("m_slider").objectReferenceValue;
    var test = row.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Test Button");
    var follow = row.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Follow Button");
    var oldIcon = row.Find("Icon");

    var rv = Group<VerticalLayoutGroup>(row, 8, new RectOffset(0, 0, 4, 10), TextAnchor.UpperLeft);
    rv.childForceExpandWidth = true;
    LE(row, -1, -1);
    if (tagRow != null)
    {
        var tso = new SerializedObject(tagRow);
        tso.FindProperty("m_layoutGroup").objectReferenceValue = rv;
        tso.FindProperty("m_indentPerLevel").intValue = 48;
        tso.FindProperty("m_statusColor").colorValue = blue30;
        tso.FindProperty("m_statusSize").floatValue = 0.8f;
        tso.FindProperty("m_memberPrefix").stringValue = "";
        tso.ApplyModifiedPropertiesWithoutUndo();
    }

    var head = Child(row, "Head", typeof(HorizontalLayoutGroup));
    head.SetSiblingIndex(0);
    Group<HorizontalLayoutGroup>(head, 16, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
    var controls = Child(row, "Controls", typeof(HorizontalLayoutGroup));
    controls.SetSiblingIndex(1);
    Group<HorizontalLayoutGroup>(controls, 16, new RectOffset(64, 0, 0, 0), TextAnchor.MiddleLeft);

    if (oldIcon != null && oldIcon.parent != head) Object.DestroyImmediate(oldIcon.gameObject);
    RowIcon(head, IconOf(setting));
    nameLabel.transform.SetParent(head, false);
    nameLabel.transform.SetSiblingIndex(1);
    Style(nameLabel, 32, white);
    nameLabel.lineSpacing = -8;
    LE(nameLabel, -1, -1, 1);
    value.transform.SetParent(head, false);
    value.transform.SetSiblingIndex(2);
    Style(value, 32, white, true, TextAlignmentOptions.MidlineRight);
    LE(value, 110, -1, 0);

    slider.transform.SetParent(controls, false);
    slider.transform.SetSiblingIndex(0);
    StyleSlider(slider);
    if (follow != null)
    {
        follow.transform.SetParent(controls, false);
        StyleButton(follow, Icon(Link) + "<space=0.6em>Follow", false, 168);
    }
    if (test != null)
    {
        test.transform.SetParent(controls, false);
        test.transform.SetAsLastSibling();
        StyleButton(test, Icon(Play) + "<space=0.6em>Test", false, 136);
    }
}

// Comfort and control rows: one line, a fixed name column so the controls line up.
HorizontalLayoutGroup OneLine(Transform row, Object setting, int icon, float labelWidth = 340)
{
    var g = Group<HorizontalLayoutGroup>(row, 16, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
    LE(row, -1, 76);
    RowIcon(row, icon);
    var label = row.GetChild(1).GetComponent<TMP_Text>();
    Style(label, 32, white);
    LE(label, labelWidth, -1, 0);
    return g;
}

foreach (var row in comfortRows)
{
    if (row.TryGetComponent(out SliderSettingBinding sb))
    {
        var so = new SerializedObject(sb);
        OneLine(row, so.FindProperty("m_setting").objectReferenceValue, IconOf(so.FindProperty("m_setting").objectReferenceValue));
        StyleSlider((Slider) so.FindProperty("m_slider").objectReferenceValue);
        var value = (TMP_Text) so.FindProperty("m_valueLabel").objectReferenceValue;
        Style(value, 32, white, true, TextAlignmentOptions.MidlineRight);
        LE(value, 96, -1, 0);
        var spacer = row.Find("Spacer");
        if (spacer != null) Object.DestroyImmediate(spacer.gameObject);
    }
    else if (row.TryGetComponent(out ChoiceStepperBinding cs))
    {
        var so = new SerializedObject(cs);
        OneLine(row, so.FindProperty("m_setting").objectReferenceValue, IconOf(so.FindProperty("m_setting").objectReferenceValue));
        StyleButton((Button) so.FindProperty("m_previousButton").objectReferenceValue, Icon(Left), false, 72, 34);
        StyleButton((Button) so.FindProperty("m_nextButton").objectReferenceValue, Icon(Right), false, 72, 34);
        var value = (TMP_Text) so.FindProperty("m_valueLabel").objectReferenceValue;
        Style(value, 32, white, true, TextAlignmentOptions.Center);
        LE(value, -1, -1, 1);
    }
    else if (row.TryGetComponent(out ToggleSettingBinding ts))
    {
        var so = new SerializedObject(ts);
        OneLine(row, so.FindProperty("m_setting").objectReferenceValue, IconOf(so.FindProperty("m_setting").objectReferenceValue));
        var toggle = (Toggle) so.FindProperty("m_toggle").objectReferenceValue;
        LE(toggle, 56, 56, 0);
        var bg = (RectTransform) toggle.targetGraphic.transform;
        SetRect(bg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var bgi = (Image) toggle.targetGraphic;
        bgi.sprite = rounded; bgi.type = Image.Type.Sliced; bgi.color = white;
        var check = (RectTransform) toggle.graphic.transform;
        SetRect(check, Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6));
        toggle.graphic.color = ulBlue;
        var cb = toggle.colors;
        cb.normalColor = white; cb.selectedColor = white; cb.highlightedColor = Color.Lerp(white, blue30, 0.45f);
        cb.pressedColor = blue30; cb.colorMultiplier = 1;
        toggle.colors = cb;
    }
}

foreach (var row in controlRows)
{
    var rb = row.GetComponent<RebindButton>();
    var so = new SerializedObject(rb);
    var label = row.GetChild(row.Find("Icon") != null ? 1 : 0).GetComponent<TMP_Text>();
    var isController = label.text.Contains("controller") || row.name.Contains("controller");
    OneLine(row, null, isController ? Gamepad : Keyboard, 180);
    // The icon says keyboard or controller; the name says the action.
    row.GetChild(1).GetComponent<TMP_Text>().text = row.name.StartsWith("Jump") ? "Jump" : "Turn";
    var field = (Button) so.FindProperty("m_rebindButton").objectReferenceValue;
    StyleButton(field, null, true, -1, 30);
    LE(field, -1, 64, 1);
    StyleButton((Button) so.FindProperty("m_resetButton").objectReferenceValue, Icon(Restore) + "<space=0.6em>Reset", false, 150);
    var led = row.GetComponentInChildren<SampleActionLed>(true);
    var li = led.GetComponent<Image>();
    li.sprite = circle; li.preserveAspect = true;
    LE(led, 28, 28, 0);
    var lso = new SerializedObject(led);
    lso.FindProperty("m_offColor").colorValue = A(blue30, 0.35f);
    lso.FindProperty("m_onColor").colorValue = white;
    lso.ApplyModifiedPropertiesWithoutUndo();
    li.color = A(blue30, 0.35f);
}

// ---------- 3. Footer ----------
var resetAll = footer.GetComponentsInChildren<Button>(true).First(b => b.GetComponent<ResetSettingsButton>() != null);
StyleButton(resetAll, Icon(Restore) + "<space=0.6em>Reset all", true, 290, 30);

var demoHeading = demos.GetChild(0).GetComponent<TMP_Text>();
Style(demoHeading, 26, blue30);
demoHeading.text = "UnityEvent listener:";
LE(demoHeading, -1, -1, 0);
var indicator = demos.Find("Vignette Indicator").GetComponent<TMP_Text>();
Style(indicator, 26, white, true);
indicator.text = Icon(Eye) + "<space=0.6em>vignette on";
LE(indicator, -1, -1, 0);

var note = footer.GetChild(footer.childCount - 1).GetComponent<TMP_Text>();
Style(note, 26, blue30, false, TextAlignmentOptions.MidlineRight);
note.text = Icon(Save) + "<space=0.6em>Changes save automatically";
LE(note, -1, -1, 0);

// ---------- 4. Canvas: wider for two columns; height follows the content ----------
var canvasRect = (RectTransform) canvas.transform;
canvasRect.sizeDelta = new Vector2(1680, 1200);
canvas.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 4;
SetRect(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
for (var pass = 0; pass < 3; pass++)
{
    Canvas.ForceUpdateCanvases();
    foreach (var t in canvas.GetComponentsInChildren<TMP_Text>(true)) t.ForceMeshUpdate();
    LayoutRebuilder.ForceRebuildLayoutImmediate(canvasRect);
    var h = Mathf.Ceil(LayoutUtility.GetPreferredHeight((RectTransform) panel));
    canvasRect.sizeDelta = new Vector2(1680, h);
}
log.Add("canvas " + canvasRect.sizeDelta);

// Stale sub-meshes from older fonts or fallback glyphs: TMP rebuilds what it needs.
foreach (var sub in canvas.GetComponentsInChildren<TMP_SubMeshUI>(true)) Object.DestroyImmediate(sub.gameObject);

AssetDatabase.SaveAssets();
EditorSceneManager.MarkSceneDirty(scene);
log.Add("saved=" + EditorSceneManager.SaveScene(scene));
return string.Join("; ", log);
