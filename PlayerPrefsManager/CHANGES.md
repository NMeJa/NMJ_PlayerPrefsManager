# Review pass — bugs fixed, guards added, layout bug fixed, color picker added

Folder layout: `Runtime/` (ships in builds, no `#if UNITY_EDITOR`) and `Editor/` (everything
else, now wrapped in `#if UNITY_EDITOR` so it's safe even if these ever end up outside a folder
literally named "Editor"). Menu: **Tools > Elinis > PlayerPrefs Manager**.

## 1. Bugs fixed

- **Wouldn't compile.** `AllTabView.cs` called `PlayerPrefsManager.GetValueType(...)` directly.
  Because the runtime namespace is `Elinis.PlayerPrefsManager.Runtime` (a namespace *and* a class
  both named `PlayerPrefsManager`, one nested inside the other), C#'s namespace lookup resolves
  the bare name to the **namespace**, not the class, from anywhere under `Elinis.*` — so that call
  didn't compile. Every other file already worked around this with the full
  `PlayerPrefsManager.Runtime.PlayerPrefsManager.X` qualifier; `AllTabView.cs` was the one place
  that didn't. Fixed with a `using PPM = Elinis.PlayerPrefsManager.Runtime.PlayerPrefsManager;`
  alias (also applied to the window, exporter and importer, so those read a lot less noisily now).

- **macOS/Linux showed zero PlayerPrefs, always.** Every tab, the exporter, and the importer all
  pulled keys from `PlayerPrefsKeyUtility.GetUserKeyToRegistryKeyMap()`, which is Windows-only and
  silently returns an empty dictionary everywhere else — even though `PlayerPrefsStorageAccessor.cs`
  (Windows/macOS/Linux) already existed in the project, it was never actually wired into the
  window. The window now owns a `PlayerPrefsStorageAccessor`, created for the right platform in
  `OnEnable`, and every tab reads from it. Export/Import take the resolved key list as a parameter
  instead of re-deriving it themselves, so they're cross-platform too now.

- **The file-watcher/registry-monitor never actually did anything.** Same root cause — nothing
  called `StartMonitoring()`. Now it does, and there's a small "live / not monitoring" indicator
  next to the storage path so you can see it's working. One catch: `RegistryMonitor`'s change
  event fires on a background thread, and `FileSystemWatcher`'s does too — touching UI Toolkit
  from there isn't safe, so the callback just flips a `volatile bool`, which the existing 0.5s
  poll (main thread) picks up on its next tick.

- **Pin / Live / Notifications / Category never respected the "Advanced" toggle.** Only the All
  tab did. A Vector3 would show as a clean consolidated entry in All, but as three loose float
  rows (`_x`/`_y`/`_z`) plus a `_ept` metadata row everywhere else. All five tabs now resolve
  through one shared `PlayerPrefsManager.TryResolveDisplayEntry(...)`, so they agree.

- **Editing an Advanced-type value silently did nothing.** The Save button only handled
  `int`/`float`/`string`; clicking Save on a bool/color/vector entry was a no-op. Save now handles
  every type (vectors/quaternion as `x,y,z[,w]`, bool as `true`/`false`, color via the new color
  field below).

- **The sort button's own arrow never updated when you clicked it** — it only changed if you
  happened to type in the search box (an unrelated leftover workaround). It now updates itself.

- **Pin and Notifications could double- or triple-fire on stale data.** `pinBtn.clicked -= null;`
  and re-registering `checkbox.RegisterValueChangedCallback(...)` on every bind look like they
  clear old handlers, but `-= null` is a no-op in C#, and nothing was unregistering the checkbox
  callback at all. Since `ListView` recycles row elements as you scroll, a pin button or
  notification checkbox could accumulate several stale handlers from previously-recycled rows and
  fire more than one of them per click. Both now stash the actual delegate in `userData` and
  properly unregister it first (the category dropdown in the All tab already did this correctly —
  same pattern, applied consistently).

- **"Last updated" timestamps reset on every recompile.** `lastUpdatedTimes` was a
  `Dictionary<string,string>` marked `[SerializeField]` directly — Unity's serializer doesn't
  support `Dictionary<,>` at all, so the attribute did nothing and the whole map silently reset on
  every domain reload (the Live tab would show everything as "just now"). Switched to the same
  parallel-list pattern already used for categories.

- **Deleting a pref could double-delete.** Harmless, but `PlayerPrefs.DeleteKey` was called right
  after `PlayerPrefsManager.DeleteKey`, which already deletes the base key in its own fallback
  case. Removed the redundant call.

## 2. Guards added

- Every editor-only file is now wrapped in `#if UNITY_EDITOR` (or `#if UNITY_EDITOR_WIN` for
  `RegistryMonitor.cs`, which P/Invokes `advapi32.dll` and has no business being compiled for
  non-Windows or for a player build at all). `Runtime/PlayerPrefsManager.cs` and
  `Runtime/PlayerPrefsManagerDemo.cs` are deliberately **not** guarded — they're meant to work at
  runtime in builds too.
- `OnEnable`/`OnDisable` now properly pair up: the accessor's monitoring thread/file watcher is
  stopped in `OnDisable` (previously nothing started it, so there was no leak yet — but adding
  monitoring without a matching stop would have created one).
- Play-mode/domain-reload event subscriptions use `-=` before `+=` so re-entering `OnEnable`
  can't double-subscribe.

## 3. Visual bug — last row clipped

Two compounding causes, both fixed:

- **Row height didn't match `fixedItemHeight`.** Rows were `minHeight: 28` (or 24 in the All tab,
  which additionally never set `fixedItemHeight` at all — it used the ListView's built-in
  default) plus 4px top/bottom padding, i.e. actually ~36px tall, while the ListViews were told
  each row is 32px (or an unset, smaller default for the All tab specifically). That deficit
  compounds down the list, and the last row runs out of the scrollable area the ListView
  allocated for it. Every row now uses an explicit `height` equal to a single shared
  `EPMStyles.RowHeight` constant, with vertical padding removed in favor of the `alignItems:
  Center` already on each row — height and `fixedItemHeight` can no longer drift apart.
- **Intermittent, tab-switch-related clipping.** Switching a tab from `display: none` back to
  `flex` and immediately calling `Rebuild()` can measure against stale (zero) layout, since Yoga
  hasn't re-laid-out the now-visible panel yet — this is the "sometimes" part. Every list now
  schedules one follow-up `Rebuild()` a tick later via `element.schedule.Execute(...)`, after
  layout has actually settled. Also added `style.minHeight = 0` to each ListView, a standard fix
  for flex children that otherwise refuse to shrink into a scrollable area.

## 4. Color display mode + color-wheel picker

- New **Hex / RGBA / Swatch** dropdown in the toolbar (persisted). It controls how color values
  are *displayed* as text everywhere (list rows, detail panel) — Hex shows `#RRGGBBAA`, RGBA
  shows `RGBA(0.20, 0.80, 0.40, 1.00)`.
- The **All tab's row list now shows a small color swatch** next to the key name for any
  color-type pref, so you can spot them while scanning the list.
- The **detail panel gets a native `ColorField`** for color-type entries — click the swatch to
  open Unity's built-in color wheel. It's gated behind the same Edit/Save/Cancel flow as
  everything else, so a stray click can't silently overwrite a value.

## 5. A few other additions

- **Copy Key** / **Copy Value** buttons in the detail panel (clipboard).
- **Overwrite confirmation** when adding a new pref whose key already exists, in both the footer
  "Add PlayerPref" form and (implicitly) anywhere `PlayerPrefsManager.HasKey` is checked.
- **Live monitoring indicator** next to the storage path (see guards section above) — the most
  visible payoff of actually wiring up the cross-platform accessor.
- Export/Import now round-trip every type (`bool`, `color`, `vector2/3/4`, `quaternion`).
  `transform` is exported for reference but intentionally not re-imported — its display string
  uses Euler angles, and parsing that back can't reconstruct the exact original quaternion.

## Left as-is, worth knowing about

- `Editor/AllTabView.cs` is fixed (it now compiles) but **still isn't used** by
  `PlayerPrefsManagerWindow`, which builds its own inline list + category dropdown for the All
  tab. Kept in case you want it as a lighter-weight alternative "All" layout; safe to delete if
  not.
- Sentinel-based raw type detection (checking against `int.MinValue`/`float.MinValue` to guess a
  plain, non-`PlayerPrefsManager` pref's type) can't distinguish "no value" from "the value
  genuinely equals the sentinel." That's an inherent limitation of Unity's `PlayerPrefs` API (it
  doesn't expose a way to ask a key's type), not something introduced here.
