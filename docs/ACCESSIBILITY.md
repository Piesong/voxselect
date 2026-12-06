# Accessibility

VoxSelect is a reading tool, so accessibility is part of the product, not an
afterthought. This document records what is implemented and how to audit it.

## Implemented

- **Per-monitor DPI awareness** and layout rounding.
- **Light, dark, and high-contrast** resource dictionaries.
- **UI languages**: English, Simplified/Traditional Chinese, Japanese, German,
  Spanish, French, Polish, Czech, Arabic.
- **Arabic RTL layout** via `FlowDirection` mirroring.
- **Keyboard focus** styling for custom buttons, toggles, nav items, and
  shortcut fields.
- **Automation names** for the voice picker, the three sliders, the shortcut
  fields, toggles, and the main window controls.
- **Plain text status** exposed in the title bar and sidebar.
- **No keyboard hook**: shortcuts use `RegisterHotKey`, so normal typing and
  assistive technology are not intercepted.
- **No auto-reading** on startup; the user controls the master switch.
- **Speech rate, pitch, and volume** can be tuned per language.
- **CLI-free operation**: every feature has a visible control or tray action.

## Audit checklist

Run this in Windows 11 with Narrator, keyboard only, and 200% scaling:

- [ ] Tab through every page; focus is always visible.
- [ ] Narrator announces the voice picker, sliders, toggles, and shortcut fields
      with meaningful names.
- [ ] Space toggles a focused switch; arrows change a focused slider.
- [ ] Escape/Enter behavior in the shortcut capture field is understandable.
- [ ] The tray menu is reachable with the keyboard (`Win+B`, arrow keys) and the
      selected-language labels are correct.
- [ ] Light/dark/high-contrast themes have readable contrast.
- [ ] Arabic UI mirrors correctly; tab order remains logical.
- [ ] 200% scaling does not clip labels or hide controls.
- [ ] Long translations (German, Czech) do not overlap the controls.
- [ ] The app can be quit without a mouse (tray menu or Alt+F4 as configured).
- [ ] Error dialogs explain how to reach the logs without reading private text.

## Known gaps

- The tray icon lives in the Windows notification overflow; pinning it is a
  Windows/user setting.
- The custom title bar is not a native caption, so some screen readers may
  announce the window differently from a stock WPF window.
- MSIX/Store accessibility metadata (Store listing) is separate from app
  accessibility and should be filled in during submission.
- Automated tests do not drive Narrator; the manual checklist above is the
  release gate.
