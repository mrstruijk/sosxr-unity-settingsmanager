// Builds the XR (Meta Quest) sample scene from the styled desktop sample: copies Sample_Scene_SettingsManager.unity,
// replaces its plain camera with a minimal XR Origin (head + two controller ray interactors driven by
// XRSampleInputActions) and lets the panel recenter in front of the player.
// Run after Samples/Samples/Tools~/StyleSample.cs, with another scene open:
//   unity command script eval --file <this file> --project-path <project>
// Re-running rebuilds the scene from the desktop sample. The Tools~ folder is ignored by Unity.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

const string Pkg = "Assets/_SOSXR/sosxr-unity-settingsmanager/Samples/";
const string Source = Pkg + "Samples/Sample_Scene_SettingsManager.unity";
const string Dir = Pkg + "XR/";
const string ScenePath = Dir + "Sample_Scene_SettingsManager_XR.unity";
const string ActionsPath = Dir + "XRSampleInputActions.inputactions";
var log = new List<string>();

Type T(string name) => Type.GetType(name) ?? throw new Exception("Type not found: " + name);
var tXROrigin = T("Unity.XR.CoreUtils.XROrigin, Unity.XR.CoreUtils");
var tPoseDriver = T("UnityEngine.InputSystem.XR.TrackedPoseDriver, Unity.InputSystem");
var tRay = T("UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor, Unity.XR.Interaction.Toolkit");
var tLine = T("UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.XRInteractorLineVisual, Unity.XR.Interaction.Toolkit");
var tManager = T("UnityEngine.XR.Interaction.Toolkit.XRInteractionManager, Unity.XR.Interaction.Toolkit");
var tActionManager = T("UnityEngine.XR.Interaction.Toolkit.Inputs.InputActionManager, Unity.XR.Interaction.Toolkit");
var tUIModule = T("UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule, Unity.XR.Interaction.Toolkit");
var tRecenter = AppDomain.CurrentDomain.GetAssemblies()
    .Select(a => a.GetType("SOSXR.SettingsManager.Samples.SampleRecenterPanel")).FirstOrDefault(t => t != null)
    ?? throw new Exception("SampleRecenterPanel not compiled yet: recompile first.");

// ---------- assets ----------
AssetDatabase.ImportAsset(ActionsPath, ImportAssetOptions.ForceUpdate);
var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
InputActionReference Ref(string map, string action) =>
    // Loaded on each call: opening a scene unloads assets loaded before it.
    AssetDatabase.LoadAllAssetsAtPath(ActionsPath).OfType<InputActionReference>().FirstOrDefault(r => r.name == map + "/" + action)
    ?? throw new Exception($"No action {map}/{action}");

// Ray line material: Sprites/Default is unlit, takes vertex colour and works in Built-in and URP.
var lineMatPath = Dir + "RayLine.mat";
var lineMat = AssetDatabase.LoadAssetAtPath<Material>(lineMatPath);
if (lineMat == null)
{
    lineMat = new Material(Shader.Find("Sprites/Default")) {name = "RayLine"};
    AssetDatabase.CreateAsset(lineMat, lineMatPath);
}

// ---------- scene: a fresh copy of the styled desktop sample ----------
if (SceneManager.GetActiveScene().path == ScenePath) EditorSceneManager.OpenScene(Source, OpenSceneMode.Single);
AssetDatabase.DeleteAsset(ScenePath);
if (!AssetDatabase.CopyAsset(Source, ScenePath)) throw new Exception("Copy failed");
var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
lineMat = AssetDatabase.LoadAssetAtPath<Material>(lineMatPath);

void Set(UnityEngine.Object target, string path, object value)
{
    var so = new SerializedObject(target);
    var p = so.FindProperty(path) ?? throw new Exception($"No {path} on {target.GetType().Name}");
    switch (value)
    {
        case bool b: p.boolValue = b; break;
        case int i when p.propertyType == SerializedPropertyType.Enum: p.enumValueIndex = i; break;
        case int i: p.intValue = i; break;
        case float f: p.floatValue = f; break;
        case string s when p.propertyType == SerializedPropertyType.Enum:
            var idx = Array.IndexOf(p.enumNames, s);
            if (idx < 0) throw new Exception($"{path}: no enum value {s} in {string.Join(",", p.enumNames)}");
            p.enumValueIndex = idx; break;
        case UnityEngine.Object o: p.objectReferenceValue = o; break;
        case Gradient g: p.gradientValue = g; break;
        default: throw new Exception("Unsupported " + path);
    }
    so.ApplyModifiedPropertiesWithoutUndo();
}

void PoseDriver(GameObject go, InputActionReference position, InputActionReference rotation, InputActionReference tracking)
{
    var d = go.AddComponent(tPoseDriver);
    foreach (var (prop, r) in new[] {("m_PositionInput", position), ("m_RotationInput", rotation), ("m_TrackingStateInput", tracking)})
    {
        Set(d, prop + ".m_UseReference", true);
        Set(d, prop + ".m_Reference", r);
    }
}

// Remove the desktop camera.
var oldCam = GameObject.Find("Main Camera");
if (oldCam != null) UnityEngine.Object.DestroyImmediate(oldCam);

// XR Interaction Manager and Input Action Manager (enables the XR actions).
new GameObject("XR Interaction Manager", tManager);
var actionManager = new GameObject("Input Action Manager", tActionManager);
{
    var so = new SerializedObject(actionManager.GetComponent(tActionManager));
    var list = so.FindProperty("m_ActionAssets");
    list.arraySize = 1;
    list.GetArrayElementAtIndex(0).objectReferenceValue = actions;
    so.ApplyModifiedPropertiesWithoutUndo();
}

// XR Origin > Camera Offset > Main Camera, Left Controller, Right Controller.
var origin = new GameObject("XR Origin (XR Rig)");
var offset = new GameObject("Camera Offset");
offset.transform.SetParent(origin.transform, false);
var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
camGo.tag = "MainCamera";
camGo.transform.SetParent(offset.transform, false);
var cam = camGo.GetComponent<Camera>();
cam.clearFlags = CameraClearFlags.SolidColor;
cam.backgroundColor = new Color(0.18f, 0.2f, 0.24f);
cam.nearClipPlane = 0.05f;
PoseDriver(camGo, Ref("Head", "Position"), Ref("Head", "Rotation"), Ref("Head", "Tracking State"));

var xrOrigin = origin.AddComponent(tXROrigin);
Set(xrOrigin, "m_Camera", cam);
Set(xrOrigin, "m_OriginBaseGameObject", origin);
Set(xrOrigin, "m_CameraFloorOffsetObject", offset);
Set(xrOrigin, "m_RequestedTrackingOriginMode", "Floor");
Set(xrOrigin, "m_CameraYOffset", 1.6f); // used without a headset, so the Editor view is at eye height

var white = Color.white;
Gradient Grad(float alpha)
{
    var g = new Gradient();
    g.SetKeys(new[] {new GradientColorKey(white, 0), new GradientColorKey(white, 1)},
        new[] {new GradientAlphaKey(alpha, 0), new GradientAlphaKey(alpha * 0.4f, 1)});
    return g;
}

void Controller(string hand, string handedness)
{
    var map = hand + " Hand";
    var go = new GameObject(hand + " Controller");
    go.transform.SetParent(offset.transform, false);
    PoseDriver(go, Ref(map, "Aim Position"), Ref(map, "Aim Rotation"), Ref(map, "Tracking State"));

    // A small marker where the controller is, since the sample has no controller models.
    var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
    marker.name = "Marker";
    UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
    marker.transform.SetParent(go.transform, false);
    marker.transform.localScale = Vector3.one * 0.03f;

    var rayGo = new GameObject("Ray Interactor");
    rayGo.transform.SetParent(go.transform, false);
    var ray = rayGo.AddComponent(tRay);
    Set(ray, "m_Handedness", handedness);
    Set(ray, "m_EnableUIInteraction", true);
    Set(ray, "m_MaxRaycastDistance", 10f);
    foreach (var (prop, performed, value) in new[]
             {
                 ("m_UIPressInput", "UI Press", "UI Press Value"),
                 ("m_SelectInput", "Select", "Select Value"),
                 ("m_ActivateInput", "UI Press", "UI Press Value")
             })
    {
        Set(ray, prop + ".m_InputSourceMode", "InputActionReference");
        Set(ray, prop + ".m_InputActionReferencePerformed", Ref(map, performed));
        Set(ray, prop + ".m_InputActionReferenceValue", Ref(map, value));
    }
    Set(ray, "m_UIScrollInput.m_InputSourceMode", "InputActionReference");
    Set(ray, "m_UIScrollInput.m_InputActionReference", Ref(map, "UI Scroll"));

    var line = rayGo.AddComponent(tLine); // adds its LineRenderer
    var lr = rayGo.GetComponent<LineRenderer>();
    lr.sharedMaterial = lineMat;
    lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    lr.receiveShadows = false;
    Set(line, "m_LineWidth", 0.006f);
    Set(line, "m_ValidColorGradient", Grad(1f));
    Set(line, "m_InvalidColorGradient", Grad(0.35f));
    Set(line, "m_BlockedColorGradient", Grad(0.35f));
}

Controller("Left", "Left");
Controller("Right", "Right");

// Event system: XR rays plus the mouse for Editor testing.
var module = UnityEngine.Object.FindAnyObjectByType(tUIModule) as Component;
if (module != null)
{
    Set(module, "m_EnableXRInput", true);
    Set(module, "m_EnableMouseInput", true);
}

// Panel: uses the XR camera, starts in front of the player, recenters on the left menu button (C in the Editor).
var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
canvas.worldCamera = cam;
canvas.transform.position = new Vector3(0f, 1.48f, 1.4f);
var recenter = canvas.gameObject.AddComponent(tRecenter);
Set(recenter, "m_recenterAction", Ref("Panel", "Recenter"));
Set(recenter, "m_head", camGo.transform);

EditorSceneManager.MarkSceneDirty(scene);
log.Add("saved=" + EditorSceneManager.SaveScene(scene));
AssetDatabase.SaveAssets();
return string.Join("; ", log);
