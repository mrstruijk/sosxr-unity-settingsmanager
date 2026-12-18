# Changelog

All notable changes to this project will be documented in this file.
The changelog format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/)

## [Unreleased]

### Added

- XR (Meta Quest) sample: the settings panel with an XR Origin, ray interactors on both controllers (`XRSampleInputActions`) and `SampleRecenterPanel`, which brings the panel in front of the player on the left menu button.
- Sample: `SampleDimWhenDisabled` fades a whole control while it is not interactable.
- Sample scripts `Tools~/BuildSample.cs`, `Tools~/StyleSample.cs` and `XR/Tools~/BuildXRSample.cs` that generate the scenes.

### Changed

- Sample redesign: Universiteit Leiden logo in a white header, two columns (Sound | Comfort and Controls), larger type and spacing, outlined secondary buttons, custom slider. Fonts: Merriweather Sans for text, Vestula for headings (not included, licensed to Leiden), Maple Mono NF for icons.

## [0.1.0] - 2026-12-16

### Fixed

- `RebindButton` showed the asset's original binding after entering Play mode, because it read the binding before the stored overrides were applied. It now calls the new `KeyBindingsSetting.EnsureApplied()` first.

### Added

- Settings as ScriptableObjects: `FloatSetting`, `IntSetting`, `BoolSetting`, `ChoiceSetting`.
- Self-applying settings: `AudioMixerVolumeSetting`, `AudioListenerVolumeSetting`, `QualityLevelSetting`, `KeyBindingsSetting`.
- `SettingsStore`: JSON file in `persistentDataPath`, written through a temporary file.
- `SettingsController`: applies a `SettingsCollection` at start; saves after changes and on pause, focus loss and quit.
- Listeners that raise UnityEvents: Float, Int, Bool, Choice.
- uGUI bindings: slider, toggle, choice stepper, dropdown, rebind button, reset button.
- Editor: stored value in the setting inspector, "Add all Settings in project", menu to show or delete the settings file.
- EditMode tests for the store, settings and key bindings.
- `AudioVolumeTag` and `TaggedAudioSource`: volume groups with any name (Music, Voice, Barry…); a source can carry several tags.
- `AudioVolumeTagRow` and `AudioVolumeTagRowSorter`: volume rows show group, status and indent from the tags, with a Follow button for members; the sorter puts members under their group. `AudioVolumeTag.Members` and `Depth`.
- `AudioVolumeTag.Group`: setting a group sets all its members; a member can then be set on its own (real value, not multiplied by the group) until the group is set again or the member is reset.
- `SettingsController.Log Saves`: logs loads and saves with the file path.
- `RebindButton.OnBindingPerformed`: a UnityEvent raised when this button's binding (not another binding of the same action) performs the action. `Enable Action` keeps the action enabled while the button is enabled.
- Sample: Leiden University house style colours (ul-blue, ul-blue-30, white; approved combinations only), Maple Mono NF font (OFL 1.1, included) and Nerd Font icons.
- Sample: an LED per rebind row, flashed through `OnBindingPerformed`.
- Sample scene: world-space settings panel with master and per-tag volume sliders (with Test buttons), snap turn, quality stepper, vignette toggle, rebind buttons, a listener demo and a reset button. Settings persist across Play sessions.
