# NMJ PlayerPrefs Manager

An extended `PlayerPrefs` API plus a cross-platform Editor window for browsing, editing, filtering,
categorising and live-monitoring every pref in a project.

Install via **Package Manager → Add package from git URL…**

```
https://github.com/NMeJa/PlayerPrefsManager.git
```

* **Unity:** 2021.2 or newer (uses C# 9 syntax: target-typed `new()`, range operators, switch expressions)
* **Dependencies:** none
* **License:** MIT

| Assembly | Platforms | Namespace |
| --- | --- | --- |
| `NMJ.Prefs.Runtime` | All | `NMJ.Prefs` |
| `NMJ.Prefs.Editor` | Editor | `NMJ.Prefs.Editor` |

---

## Runtime API — `PlayerPrefsManager`

A static class that adds `bool`, `Color`, `Vector2/3/4`, `Quaternion` and `Transform` on top of
Unity's `int`/`float`/`string`.

```csharp
using UnityEngine;
using NMJ.Prefs;

PlayerPrefsManager.SetBool("MusicOn", true);
PlayerPrefsManager.SetColor("UiTint", Color.cyan);
PlayerPrefsManager.SetVector3("SpawnPoint", transform.position);
PlayerPrefsManager.SetTransform("PlayerCheckpoint", player);
PlayerPrefsManager.Save();

bool music  = PlayerPrefsManager.GetBool("MusicOn", true);
Vector3 pos = PlayerPrefsManager.GetVector3("SpawnPoint");
PlayerPrefsManager.LoadTransform("PlayerCheckpoint", player);
```

### Setters / getters

| Type | Write | Read |
| --- | --- | --- |
| `bool` | `SetBool(key, value)` | `GetBool(key, defaultValue = false)` |
| `int` | `SetInt(key, value)` | `GetInt(key, defaultValue = 0)` |
| `float` | `SetFloat(key, value)` | `GetFloat(key, defaultValue = 0f)` |
| `string` | `SetString(key, value)` | `GetString(key, defaultValue = "")` |
| `Color` | `SetColor(key, value)` | `GetColor(key, defaultValue)` |
| `Vector2` | `SetVector2(key, value)` | `GetVector2(key, defaultValue = default)` |
| `Vector3` | `SetVector3(key, value)` | `GetVector3(key, defaultValue = default)` |
| `Vector4` | `SetVector4(key, value)` | `GetVector4(key, defaultValue = default)` |
| `Quaternion` | `SetQuaternion(key, value)` | `GetQuaternion(key, defaultValue = identity)` |
| `Transform` | `SetTransform(key, transform)` | `GetTransformData(key, defaultTransform = null)` → `TransformData`<br>`LoadTransform(key, target, defaultTransform = null)` applies it directly |

`TransformData` is a struct of `position` / `rotation` / `scale`.

### Storage layout

Every write records a type-metadata key alongside the value:

| Logical key | Keys actually written |
| --- | --- |
| `MusicOn` (bool) | `MusicOn` (int 0/1), `MusicOn_ept` (`"bool"`) |
| `UiTint` (color) | `UiTint` (`"RRGGBBAA"` string), `UiTint_ept` (`"color"`) |
| `SpawnPoint` (vector3) | `SpawnPoint_x`, `_y`, `_z` (floats), `SpawnPoint_ept` (`"vector3"`) |
| `Aim` (vector4 / quaternion) | `Aim_x`, `_y`, `_z`, `_w`, `Aim_ept` |
| `Checkpoint` (transform) | `_px _py _pz`, `_rx _ry _rz _rw`, `_sx _sy _sz`, `Checkpoint_ept` |

> The `_ept` suffix is a leftover of an earlier name for this package and is deliberately frozen —
> it is written into real user data, so renaming it would orphan every pref already stored by a
> shipped build.

### Utilities

| Method | Description |
| --- | --- |
| `GetValueType(key)` | `"bool"`, `"color"`, `"vector3"`, … or `"unknown"` when there is no `_ept` metadata. |
| `ValidateType(key, expectedType)` | `true` when the stored type matches, or is unknown. |
| `IsMetadataKey(key)` | `true` for `*_ept` keys. |
| `IsComponentKey(key)` | `true` for `*_x`, `*_py`, `*_sz`, … belonging to a typed base key. |
| `GetAdvancedValueString(key)` | Display string for any type (`"(1.00, 2.00, 3.00)"`, `"RGBA(…)"`, `"True"`, …). |
| `GetTrackingKey(rawKey)` | Maps a component subkey back to its logical key (`"Spawn_x"` → `"Spawn"`). |
| `TryResolveDisplayEntry(rawKey, preferAdvanced, out type, out displayValue)` | The single resolver used by every Editor tab. Hides `_ept` keys always; with `preferAdvanced` it folds component subkeys into one entry, otherwise it lists them raw. Falls back to sentinel-based int/float/string detection for prefs written through plain `UnityEngine.PlayerPrefs`. |
| `HasKey(key)` | Checks the base key, the `_ept` key and every component suffix. |
| `DeleteKey(key)` | Deletes the value (or all component keys) **and** the `_ept` metadata. |
| `DeleteAll()` / `Save()` | Pass-through to `PlayerPrefs`. |

### `PlayerPrefsManagerDemo`

A `MonoBehaviour` showcase. Context-menu commands **Save / Load & Print / Delete Sample PlayerPrefs**
write `Demo_*` keys of every supported type; `showOnGUI` draws the same three buttons in play mode.

---

## Editor window

`Tools ▸ NMJ ▸ PlayerPrefs Manager`

### Header

A read-only **Path** field showing where prefs physically live on this platform, plus a
**live / not monitoring** indicator for the storage watcher.

| Platform | Location |
| --- | --- |
| Windows | `HKCU\SOFTWARE\Unity\UnityEditor\<Company>\<Product>` |
| macOS | `~/Library/Preferences/unity.<Company>.<Product>.plist` |
| Linux | `~/.config/unity3d/<Company>/<Product>/prefs` |

Key discovery is abstracted behind `PlayerPrefsStorageAccessor` with a `WindowsPrefStorage`
(registry + `RegistryMonitor` P/Invoke on `advapi32.dll`), `MacPrefStorage` (`plutil` +
`FileSystemWatcher`) and `LinuxPrefStorage` (XML + `FileSystemWatcher`) implementation. Watcher
callbacks arrive on a background thread, so they only set a `volatile bool` that the main-thread
0.5 s poll picks up.

### Tabs

| Tab | What it does |
| --- | --- |
| **All** | Split view: key list (with an inline **category dropdown** and a colour swatch for colour prefs) on the left, detail panel on the right. |
| **Pin** | Star prefs to keep them at the top. Shows an **update counter** per key, with the last 30 value changes in the tooltip. |
| **Live** | Every pref sorted by **last-changed time**, newest first. |
| **Hide & Seek** | Filter rules — hide any key *containing* a string, with exact-match exceptions, toggled per tab (All / Pin / Live). |
| **Notifications** | Per-key checkbox. Tracked keys pop a sliding toast window in the top-right when their value changes or the key is deleted. Tracked keys persist in `EditorPrefs`. |
| **Category** | Sub-tab per category with the prefs assigned to it. Categories are created from the All tab's row dropdown (`Add New…`). |

### Toolbar (All tab)

| Control | Description |
| --- | --- |
| Search | Case-insensitive substring match on the key name. |
| Type filter | `All`, `int`, `float`, `string`, `bool`, `color`, `vector2/3/4`, `quaternion`, `transform`. |
| Sort | Cycles `--` → `A-Z` → `Z-A`. |
| **Advanced** | On: a `Vector3` shows as one row. Off: its `_x`/`_y`/`_z` float components are listed individually. |
| **Hide System** | Hides Unity internals (`unity.*`, `unity_*`, `screenmanager*`, `com.unity.*`, `unitygraphicsquality`, `unityselectmonitor`). |
| Colour mode | `Hex` (`#RRGGBBAA`), `RGBA` (`RGBA(0.20, 0.80, …)`) or `Swatch` — display only. |
| Refresh / Delete All / Export JSON / Import JSON | See below. |

### Detail panel

Read-only **Key** / **Type** / **Value** fields, plus a native `ColorField` for colour prefs.
**Edit → Save / Cancel** gates every change; **Delete** asks for confirmation. **Copy Key** and
**Copy Value** write to the system clipboard.

Editing formats: vectors and quaternions as `x,y,z` / `x,y,z,w`; bools as `true`/`false`; colours via
the swatch's colour wheel. `transform` prefs are read-only in the panel.

### Footer

**Add New PlayerPref** — key, type dropdown and value, with an overwrite confirmation when the key
already exists.

### Export / Import

`PlayerPrefsExporter.ExportAllPrefsAsJson` writes:

```json
{
  "prefs": [
    { "key": "MusicOn",    "type": "bool",    "value": "True" },
    { "key": "UiTint",     "type": "color",   "value": "RGBA(0.00, 1.00, 1.00, 1.00)" },
    { "key": "SpawnPoint", "type": "vector3", "value": "(1.00, 2.00, 3.00)" }
  ]
}
```

`PlayerPrefsImporter.ImportAllPrefsFromJson` round-trips `int`, `float`, `string`, `bool`, `color`,
`vector2/3/4` and `quaternion`. `transform` entries are exported for reference only — the display
string uses Euler angles, which cannot reconstruct the original quaternion exactly.

### Supporting scripts

| Script | Role |
| --- | --- |
| `EPMStyles` | Row height constant, zebra colours, per-type badge colours, panel/toolbar colours. |
| `PlayerPrefsKeyUtility` | `IsSystemKey`, `GetStoragePath`. |
| `PlayerPrefChangeNotifier` | Static 0.5 s poller for tracked keys; persists the tracked set in `EditorPrefs`. |
| `PlayerPrefNotificationWindow` | The sliding toast popup. |
| `TextInputDialog` | Small modal used for "new category". |
| `RegistryMonitor` | `RegNotifyChangeKeyValue` wrapper for live registry watching (Windows). |
| `PlayerPrefsManagerTestUtility` | `Tools ▸ NMJ ▸ Run Test & Populate Sample Data` — writes `Test_*` prefs of every type and verifies the read-back. |

---

## Known limitations

* Type detection for prefs written through plain `UnityEngine.PlayerPrefs` (no `_ept` metadata) uses
  `int.MinValue` / `float.MinValue` sentinels and cannot distinguish "absent" from "genuinely equal
  to the sentinel". `PlayerPrefs` exposes no type query, so this is inherent.
* Export uses display strings, so `float` values round-trip at 4 decimals and vector components at 2.
* Editing a value in the detail panel can be interrupted by the 0.5 s refresh poll, which re-reads
  the field.
* `Editor/AllTabView.cs` is not wired into the window; it is a spare, lighter-weight "All" list layout.
* `Editor/ImageManager.cs` expects icon PNGs (`refresh.png`, `trash.png`, `sort*.png`,
  `watching.png`, `os_*_icon.png`) that are not in the repository, and nothing currently calls it.
* The window's colours are tuned for the dark Editor skin.
* Every write stores a second `_ept` metadata key, which roughly doubles the number of raw entries
  in the registry/plist.

## License

MIT — see [LICENSE.md](LICENSE.md).
