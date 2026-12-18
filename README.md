# SOSXR Settings Manager

In-game settings for Unity: volume, quality level, key bindings, and any float, int, bool or choice you need. Works on desktop and on Meta Quest.

- By: Maarten R. Struijk Wilbrink
- For: Leiden University SOSXR
- Fully open source: Feel free to add to, or modify, anything you see fit.

## Installation

1. Open the Unity project you want to install this package in.
2. Open the Package Manager window.
3. Click on the `+` button and select `Add package from git URL...`.
4. Paste the URL of this repo into the text field and press `Add`. Make sure it ends with `.git`.

## Dependencies

- `com.unity.inputsystem` 1.11 or newer (key bindings, rebind UI)
- `com.unity.ugui` 2.0 or newer (uGUI and TextMeshPro)
- For Quest UI: XR Interaction Toolkit in your project. The package itself does not depend on it.

## How it works

Every setting is a **ScriptableObject asset**. The UI, your scripts and other assets all reference the same asset.

```
 UI control  ──binding──▶  Setting asset  ──C# event──▶  SettingListener ──UnityEvent──▶ any component
 (Slider…)  ◀─refresh───   (stores value)  ──Apply()──▶  engine (mixer, QualitySettings, InputActions)
                                │
                          SettingsStore ──▶ persistentDataPath/settings.json
```

- The **setting** owns the value. Setting `Value` clamps it, stores it, applies it and raises `Changed`.
- **Bindings** keep a uGUI control and a setting in sync both ways.
- **Listeners** turn a setting's change into a UnityEvent, which you wire in the Inspector.
- **Self-applying settings** push their value to the engine themselves: `AudioMixerVolumeSetting`, `AudioListenerVolumeSetting`, `QualityLevelSetting`, `KeyBindingsSetting`.
- **`SettingsController`** applies every setting in a `SettingsCollection` at start, and saves to disk.

### Why the UnityEvent is on a listener, not on the UI

Raising a UnityEvent straight from the UI control has two problems:

1. The event only fires when someone moves the control. At startup the saved value is never applied, unless the menu is open.
2. Values changed elsewhere (a reset button, code, a second menu) skip the event.

So the UnityEvent sits on a `SettingListener` in the scene, which listens to the setting. It fires once on enable with the loaded value, and again on every change, whatever caused it. The event cannot live on the setting asset itself: assets cannot reference scene objects.

Use UnityEvents for scene-specific reactions (a light, a vignette, a subtitle object). Engine-wide settings such as quality and volume apply themselves, so they work in every scene without wiring.

## Quick start

1. Create settings: `Assets > Create > SOSXR > Settings > …`. For example a `Audio Mixer Volume Setting` named `MasterVolume`, a `Quality Level Setting`, a `Bool Setting` named `Vignette`.
2. Create a `Settings Collection` and click **Add all Settings in project**.
3. Add a `SettingsController` to a GameObject in your first scene and assign the collection.
4. Build a menu with uGUI controls and add a binding to each:
   - `Slider Setting Binding` for a `FloatSetting` (volume)
   - `Toggle Setting Binding` for a `BoolSetting`
   - `Choice Stepper Binding` (previous/next buttons) or `Dropdown Setting Binding` for a `ChoiceSetting` (quality)
   - `Rebind Button` for one binding of an action, through a `KeyBindingsSetting`
   - `Reset Settings Button` to reset a collection or one setting
5. For anything else, add a `Float/Int/Bool/Choice Setting Listener` and wire its UnityEvent.

From code:

```csharp
[SerializeField] private FloatSetting m_mouseSensitivity;

private void OnEnable() => m_mouseSensitivity.Changed += OnSensitivityChanged;
private void OnDisable() => m_mouseSensitivity.Changed -= OnSensitivityChanged;

private void Update() => _look *= m_mouseSensitivity.Value;
```

## Settings

| Type | Value | Applies itself to |
|------|-------|-------------------|
| `FloatSetting` | float, min/max/step | – |
| `IntSetting` | int, min/max | – |
| `BoolSetting` | bool | – |
| `ChoiceSetting` | index into a list of labels | – |
| `AudioMixerVolumeSetting` | 0–1 | An exposed AudioMixer parameter, in dB |
| `AudioListenerVolumeSetting` | 0–1 | `AudioListener.volume` |
| `AudioVolumeTag` | 0–1 | Every AudioSource with a `TaggedAudioSource` that lists this tag |
| `QualityLevelSetting` | Quality level index | `QualitySettings.SetQualityLevel` |
| `KeyBindingsSetting` | Input System overrides JSON | An `InputActionAsset` |

Give every setting a stable **Key** (filled with the asset name the first time). The key names the value in the settings file, so renaming the asset is safe, but changing the key loses the stored value.

Make your own: derive from `Setting<T>`, implement `Serialize`/`TryDeserialize`, and override `Apply()` if it should change the engine.

## Volume per tag

For more than one master slider, tag your AudioSources:

1. Create an `Audio Volume Tag` asset for each group. Name it anything: `Music`, `UI`, `Voice`, or a character such as `Barry` or `Avasarala`.
2. Add a `Tagged Audio Source` to each AudioSource and list its tags.
3. Set the volume you want at full settings in the component's `Base Volume`. The component owns `AudioSource.volume` and sets it to base volume × the tags' values.
4. Give each tag a `Slider Setting Binding`, and add the tags to your `SettingsCollection`.

### Groups

Set a tag's `Group` to make it a member, for example `Barry` and `Avasarala` in `Voice`. Tag each character's AudioSource with the character's tag only.

- Setting the group sets every member to the same value: Voice to 50% puts Barry and Avasarala at 50%.
- A member can then be set on its own. Avasarala to 75% plays her at 75%, while Barry stays at 50%. A member's value is its real volume, not a factor on top of the group.
- Setting the group again pulls every member back to it, including Avasarala. Resetting a member also makes it follow the group again.
- `AudioVolumeTag.IsOverridingGroup` tells whether a member was set on its own.

To show groups in the menu without laying them out by hand, add an `Audio Volume Tag Row` to each tag's slider row, and an `Audio Volume Tag Row Sorter` to the rows' parent. Everything comes from the tags' `Group`:

- The row's name label gets the tag's name and a status line: `group of Barry, Avasarala`, `follows Voice`, or `own level · Voice is 50%`. Leave the slider binding's name label empty.
- Members are indented one step per group level (`Indent Per Level` on the row's layout group).
- The optional `Follow` button appears on members only, and is clickable while the member has its own level. It makes the member follow its group again.
- The sorter places each group's members right after the group's row. Other children keep their place.
- Groups can be nested. A tag that is the group of another tag on the same source is skipped there, so tagging a source with both `Voice` and `Avasarala` still plays it at Avasarala's value.

Tags are assets, not strings, so a typo cannot create a group without a slider, and each tag saves under its own key. Master volume (`AudioListenerVolumeSetting`) still scales everything on top.

## Persistence

- One JSON file: `Application.persistentDataPath/settings.json`. On Android and Quest this is the app's private internal storage: no permissions, kept across updates, removed on uninstall.
- Writes go to `settings.json.tmp` first, then replace the file. A crash during a save keeps the old file. An unreadable file is renamed to `settings.json.corrupt` and defaults are used.
- `SettingsController` saves one second after the last change (so dragging a slider writes once), and when the app pauses or loses focus. **On Quest, the pause save is the one that counts**: taking off the headset or opening the system menu pauses the app, and the OS may end a paused app without `OnApplicationQuit`.
- Without a `SettingsController`, call `SettingsStore.Default.Save()` yourself.
- Turn on `Log Saves` on the `SettingsController` to see every load and save, with the file path, in the Console.
- Editor: `Tools > SOSXR > Settings Manager > Show Settings File` / `Delete Saved Settings`. The setting inspector shows the stored value.

## Meta Quest

UI:

- Use a **World Space** Canvas with a `TrackedDeviceGraphicRaycaster`, and an `XR UI Input Module` on the EventSystem (XR Interaction Toolkit). The bindings use plain uGUI controls, so they work with ray and poke interactors.
- Keep the canvas about 1–2 m away; make controls large (buttons ≥ 4 cm in world space).
- Prefer `Choice Stepper Binding` over dropdowns: a dropdown's pop-up list is hard to hit with a ray and can open outside the panel.

Quality:

- `QualityLevelSetting` lists the Quality levels. Enable only the levels you want to offer for Android in `Project Settings > Quality`.
- For render scale, refresh rate and foveation, use a `FloatSetting`/`ChoiceSetting` with a listener that calls your XR provider's API, for example the URP asset's `renderScale` or `XRDisplaySubsystem.TryRequestDisplayRefreshRate`.

Key bindings:

- `Rebind Button` works with controller buttons. It waits `Start Delay` and for the click's trigger press to be released, so the click is not taken as the new binding.
- XR controllers report tracking and finger-touch as held buttons. The rebind button excludes these (`Excluded Controls`).
- Keep a `Timeout` above 0 on Quest: there is no Escape key to cancel.
- Rebinds are **overrides**, stored in `settings.json`. They never change the `.inputactions` file, so the Input Actions window keeps showing the original bindings. That is intended: the asset holds the defaults, and "Reset" goes back to them. To see the live binding, look at the rebind button or `GetBindingDisplayString`.
- Code that reads bindings before `SettingsController.Start` (for example in `OnEnable`) should call `KeyBindingsSetting.EnsureApplied()` first. `RebindButton` does.
- Overrides apply to the `InputActionAsset` the setting references. XR Interaction Toolkit's input action references and a single `PlayerInput` use that asset. A second `PlayerInput` uses a copy and does not get them.

## Sample

`Samples/Samples/Sample_Scene_SettingsManager.unity` is a world-space settings panel:

- Master volume (`AudioListenerVolumeSetting`) and five tag sliders: Music, UI, Voice, Barry and Avasarala. Four AudioSources under `Audio Sources` carry those tags; Barry and Avasarala are also Voice. Each row's Test button plays a generated tone (`SampleBeeper`) on its sources.
- Snap turn angle (`FloatSetting`, 15° steps) on a slider.
- Quality on a previous/next stepper, comfort vignette on a toggle.
- Two rebind buttons for the `Jump` action in `SampleInputActions`: the keyboard binding and the right controller's primary button. Each `RebindButton` raises **On Binding Performed** when its own binding performs the action; in the sample that event calls `SampleActionLed.Flash()` on the LED at the end of the row, so you can check a rebind. `RebindButton` enables the action itself while enabled (**Enable Action**), so the event fires even if nothing else enables it. In the Editor, click the Game view first: keyboard input only reaches Play mode while the Game view has focus.
- A listener demo wired in the Inspector: an indicator that a `BoolSettingListener` turns on and off with the vignette setting.
- A "Reset all to defaults" button.

The scene has a plain camera so it works in the Editor with the mouse. If XR Interaction Toolkit is installed, the scene uses its `XRUIInputModule` and `TrackedDeviceGraphicRaycaster`. For Quest, use the XR sample below.

The setting assets are in `Samples/Samples/Settings`, with the `SampleSettings` collection.

Look: the panel follows the Leiden University house style.
- A white header with the Universiteit Leiden logo (`Samples/Samples/Sprites/UniversiteitLeiden_Logo.png`), then the settings on ul-blue `#001158` in two columns: Sound, and Comfort with Controls. Square corners on the panel; 4 px corners on buttons and fields.
- Text and icons on ul-blue are white. Secondary text, rules and the slider track use ul-blue-30 `#B2B8CD`, never as a ground behind text.
- Value fields (bindings), the slider fill and the one primary action (Reset all) are white with ul-blue text. Other buttons are outlined in white with white text; disabled buttons fade (`SampleDimWhenDisabled`).
- Key words are bold, so state never relies on colour alone.

Fonts, in `Samples/Samples/Fonts/`:
- Body text: Merriweather Sans (SIL Open Font License 1.1, `Merriweather/Merriweather-OFL.txt`). Static TMP assets of the Regular and Bold instances, so builds need no font file.
- Headings and title: Vestula, the Universiteit Leiden typeface. It is licensed to Leiden (all rights reserved), so it is **not** in the package: put `vestula-regular.ttf` and `vestula-semibold.ttf` in `Samples/Samples/Fonts/Vestula/` and run `Samples/Samples/Tools~/StyleSample.cs`. The scenes were styled with Vestula: without the files, the headings and title show TMP's default font until you run `StyleSample.cs`, which then uses Merriweather Sans for them.
- Icons: Maple Mono NF with Nerd Font icons (Material Design set, `U+F0001`–`U+F1AF0`), SIL OFL 1.1 (`MapleMono-OFL.txt`). It is the fallback of the text fonts, so icons can sit in any text: put the code point in the string, for example `char.ConvertFromUtf32(0xF0493)` for a cog.

The scene is generated: `Samples/Samples/Tools~/BuildSample.cs` builds it and `Tools~/StyleSample.cs` styles it. Run them with `unity command script eval --file <script>`. Unity ignores `Tools~` folders.

## XR sample (Meta Quest)

`Samples/XR/Sample_Scene_SettingsManager_XR.unity` is the same panel for a headset. Import the **Samples** sample too: the XR scene uses its settings, fonts, sprites and scripts.

- `XR Origin (XR Rig)` with Floor tracking: the camera and both controllers are driven by `TrackedPoseDriver`s on the actions in `XRSampleInputActions`. Each controller has an `XRRayInteractor` with a line; the trigger presses UI, the thumbstick scrolls.
- `SampleRecenterPanel` puts the panel 1.4 m in front of the player shortly after start, and again when you press the left controller's menu button (C on the keyboard).
- The rebind rows work with the controllers as in the desktop sample.

Requirements, set up in your project:
- XR Interaction Toolkit 3.x.
- An XR plug-in: OpenXR with the Meta Quest feature group (or the Meta XR SDK), enabled for Android in **Project Settings > XR Plug-in Management**.
- Android build target with the Quest settings (IL2CPP, ARM64, Vulkan or OpenGLES3).

In the Editor without a headset the camera stays at the floor (Floor tracking has no head height), so the panel shows at eye level only on the device. To test in the Editor, add the XR Device Simulator from the XR Interaction Toolkit samples.

`Samples/XR/Tools~/BuildXRSample.cs` rebuilds the scene from the styled desktop scene.

## Tests

EditMode tests in `Tests/Editor`:

- `PackageManifestTests`: checks `package.json`.
- `SettingsStoreTests`: save/load round trip, temp-file recovery, corrupt files.
- `SettingTests`: defaults, clamping, change events, reset, invariant-culture floats.
- `KeyBindingsSettingTests`: overrides survive a save and reload, reset removes them.
- `TaggedAudioSourceTests`: volume is base × tags, missing tags count as 1, one tag scales several sources.
