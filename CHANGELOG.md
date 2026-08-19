# Changelog

All notable changes to this package are documented here.
This project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0]

First release as a standalone package. Previously shipped inside
[NMJToolBox](https://github.com/NMeJa/NMJToolBox).

### Package

- Split out of NMJToolBox into its own repository and UPM package,
  `com.nmj_gd.playerprefsmanager`. The two share no code.
- Namespaces renamed `Elinis.PlayerPrefsManager.Runtime` → `NMJ.Prefs` and
  `Elinis.PlayerPrefsManager.Editors` → `NMJ.Prefs.Editor`; assemblies renamed to
  `NMJ.Prefs.Runtime` and `NMJ.Prefs.Editor`.
- **This removes the need for the `using PPM = …` alias that every file used to carry.** The old
  namespace `Elinis.PlayerPrefsManager` and the class `PlayerPrefsManager` collided, so from
  anywhere under `Elinis.*` the bare class name resolved to the *namespace* instead of the class.
  `NMJ.Prefs` does not contain a member named `PlayerPrefs` or `PlayerPrefsManager` above the
  class, so both `PlayerPrefsManager` and `UnityEngine.PlayerPrefs` now resolve normally.
- Menu moved from `Tools ▸ Elinis` to `Tools ▸ NMJ`.
- The `_ept` type-metadata key suffix is **unchanged**. It is written into real user data, so
  renaming it would orphan every pref already stored by a shipped build.
- The `EditorPrefs` key holding notification-tracked pref names moved to
  `NMJ.Prefs.PlayerPrefChangeNotifier_TrackedKeys`; per-user notification checkboxes need to be
  re-ticked once.

### Fixed (carried over from the pre-split review pass)

- **Would not compile.** `AllTabView.cs` called `PlayerPrefsManager.GetValueType(…)` unqualified,
  which hit the namespace/class collision described above.
- **macOS and Linux showed zero PlayerPrefs, always.** Every tab, the exporter and the importer
  read keys from a Windows-only registry helper that silently returned an empty dictionary
  elsewhere, even though a cross-platform `PlayerPrefsStorageAccessor` already existed unused. The
  window now owns an accessor built for the current platform and every tab reads through it.
- **The registry monitor / file watcher never ran** — nothing called `StartMonitoring()`. It now
  starts in `OnEnable`, stops in `OnDisable`, and a *live / not monitoring* indicator sits next to
  the storage path. Watcher callbacks arrive on a background thread, so they only set a
  `volatile bool` that the main-thread poll consumes.
- **Pin / Live / Notifications / Category ignored the "Advanced" toggle.** A `Vector3` showed as
  one consolidated row in All but as three loose `_x`/`_y`/`_z` floats plus an `_ept` row
  everywhere else. All five tabs now resolve through one shared
  `PlayerPrefsManager.TryResolveDisplayEntry(…)`.
- **Editing an advanced-type value did nothing.** Save only handled `int`/`float`/`string`; it now
  handles every type (vectors/quaternion as `x,y,z[,w]`, bool as `true`/`false`, colour via a
  native `ColorField`).
- **The sort button's arrow never updated** unless you happened to type in the search box.
- **Pin buttons and notification checkboxes could fire several times per click.** `ListView`
  recycles row elements, and `pinBtn.clicked -= null` is a no-op in C#, so stale handlers
  accumulated. Both now stash the delegate in `userData` and unregister it properly.
- **"Last updated" timestamps reset on every recompile.** The backing field was a
  `[SerializeField] Dictionary<string,string>`, which Unity's serializer ignores entirely.
  Replaced with the parallel-list pattern already used for categories.
- **Last list row was clipped.** Row heights disagreed with each ListView's `fixedItemHeight`;
  both now derive from a single `EPMStyles.RowHeight`. A one-tick deferred `Rebuild()` handles the
  intermittent case where a tab is measured before layout settles after `display: none` → `flex`.
- Removed a redundant `PlayerPrefs.DeleteKey` that double-deleted on the fallback path.

### Added (carried over)

- **Hex / RGBA / Swatch** colour display mode in the toolbar, plus a colour swatch beside
  colour-typed keys in the list and a native colour wheel in the detail panel.
- **Copy Key** / **Copy Value** buttons.
- Overwrite confirmation when adding a pref whose key already exists.
- Export/Import round-trip `bool`, `color`, `vector2/3/4` and `quaternion`. `transform` is exported
  for reference but not re-imported — its display string uses Euler angles, which cannot
  reconstruct the original quaternion exactly.

### Known issues

See **Known limitations** in [README.md](README.md).
