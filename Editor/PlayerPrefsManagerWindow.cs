using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace NMJ.Prefs.Editor
{
	public class PlayerPrefsManagerWindow : EditorWindow
	{
		private enum ColorDisplayMode
		{
			Hex,
			Rgba,
			Swatch
		}

		// Cross-platform key discovery (registry on Windows, plist on macOS, xml prefs on Linux).
		// Wiring this up is what makes the tool actually show anything on macOS/Linux - it
		// previously relied solely on a Windows-only registry lookup that returned an empty map
		// everywhere else, so every tab silently showed zero PlayerPrefs on non-Windows editors.
		private PlayerPrefsStorageAccessor storageAccessor;

		// Set from PlayerPrefsStorageAccessor's watcher callback, which can fire on a background
		// thread (RegistryMonitor uses its own Thread; FileSystemWatcher uses a pool thread).
		// Touching EditorWindow/UI Toolkit state directly from there isn't safe, so the callback
		// only flips this flag and PollPrefs (main thread) picks it up on its next tick.
		private volatile bool externalChangeDetected;

		private ListView leftPane;
		private LiveTabView liveTabView;
		private PinTabView pinTabView;
		private HideSeekTabView hideSeekTabView;
		private NotificationsTabView notificationsTabView;
		private CategoryTabView categoryTabView;
		private VisualElement categoryTabContent;

		private List<(string key, string type, string value)> allTabEntries = new();
		private List<string> playerPrefKeys = new();
		private double lastCheckTime;
		private int lastPrefsCount;
		private ToolbarSearchField searchField;
		private Button sortButton;
		private Label monitorStatusLabel;
		private string lastSelectedKey = string.Empty;

		// Detail panel controls - promoted to fields (were local variables inside CreateGUI) so
		// RefreshPlayerPrefsList/UpdateDetailsPanel can reach them directly instead of the old
		// fragile approach of walking the visual tree by child index to "rediscover" them, which
		// would have silently broken the moment the panel's layout changed (e.g. adding ColorField).
		private TextField keyField;
		private TextField typeField;
		private TextField valueField;
		private ColorField colorField;
		private Button editButton, saveButton, cancelButton, deleteButton;
		private string originalTextValue = string.Empty;
		private Color originalColorValue;

		[SerializeField] private bool showAdvancedValues;
		[SerializeField] private bool hideSystemPrefs = true;
		[SerializeField] private int sortOrderIndex;
		[SerializeField] private int colorDisplayModeIndex;

		[SerializeField] private int currentTabIndex;
		[SerializeField] private List<string> serializedPinnedKeys = new();
		[SerializeField] public HidePlayerPrefItem[] HidePlayerPrefContains = Array.Empty<HidePlayerPrefItem>();
		private HashSet<string> pinnedKeys = new();

		// Category tracking - stored as parallel lists because Unity can't serialize
		// Dictionary<,> directly, then rebuilt into prefCategories in OnEnable.
		[SerializeField] private List<string> availableCategories = new() { "UnCategorized" };
		[SerializeField] private List<string> categoryKeys = new();
		[SerializeField] private List<string> categoryValues = new();
		private readonly Dictionary<string, string> prefCategories = new();

		// Last-updated timestamps - same parallel-list trick. The original field was declared
		// [SerializeField] directly on a Dictionary<string,string>, which Unity's serializer
		// silently ignores (it doesn't support Dictionary<,>), so every domain reload quietly
		// wiped all "last updated" timestamps and the Live tab would show everything as
		// "just now" until new changes happened.
		[SerializeField] private List<string> lastUpdatedKeys = new();
		[SerializeField] private List<string> lastUpdatedValues = new();
		private readonly Dictionary<string, string> lastUpdatedTimes = new();
		private HashSet<string> currentPlayerPrefs = new();

		private readonly Dictionary<string, int> updateCounts = new();
		private readonly Dictionary<string, string> lastKnownValuesForCounting = new();
		private readonly Dictionary<string, List<(string value, string timestamp)>> changeHistory = new();
		private const int MAX_HISTORY_ENTRIES = 30;
		private readonly Dictionary<string, string> lastKnownValues = new();

		private string selectedTypeFilter = "All";

		[MenuItem("Tools/NMJ/PlayerPrefs Manager")]
		public static void ShowWindow()
		{
			var wnd = GetWindow<PlayerPrefsManagerWindow>();
			wnd.titleContent = new GUIContent("PlayerPrefs Manager");
			wnd.minSize = new Vector2(720, 450);
			wnd.maxSize = new Vector2(1920, 1080);
		}

		// ========== LIFECYCLE ==========

		private void OnEnable()
		{
			string pathToPrefs;
#if UNITY_EDITOR_WIN
			pathToPrefs = @"SOFTWARE\Unity\UnityEditor\" + Application.companyName + @"\" + Application.productName;
			storageAccessor = new WindowsPrefStorage(pathToPrefs);
#elif UNITY_EDITOR_OSX
			pathToPrefs = "Library/Preferences/unity." + Application.companyName + "." + Application.productName + ".plist";
			storageAccessor = new MacPrefStorage(pathToPrefs);
#elif UNITY_EDITOR_LINUX
			pathToPrefs = ".config/unity3d/" + Application.companyName + "/" + Application.productName + "/prefs";
			storageAccessor = new LinuxPrefStorage(pathToPrefs);
#endif

			if (storageAccessor != null)
			{
				storageAccessor.PrefEntryChangedDelegate = () => externalChangeDetected = true;
				storageAccessor.StartMonitoring();
			}

			// Rebuild category dictionary + last-updated map from serialized lists.
			prefCategories.Clear();
			for (var i = 0; i < Math.Min(categoryKeys.Count, categoryValues.Count); i++)
				prefCategories[categoryKeys[i]] = categoryValues[i];

			lastUpdatedTimes.Clear();
			for (var i = 0; i < Math.Min(lastUpdatedKeys.Count, lastUpdatedValues.Count); i++)
				lastUpdatedTimes[lastUpdatedKeys[i]] = lastUpdatedValues[i];

			pinnedKeys = new HashSet<string>(serializedPinnedKeys);

			PlayerPrefChangeNotifier.Initialize();

			EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
			EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
			EditorApplication.update -= PollPrefs;
			EditorApplication.update += PollPrefs;
		}

		private void OnDisable()
		{
			storageAccessor?.StopMonitoring();
			EditorApplication.update -= PollPrefs;
			EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
			PlayerPrefChangeNotifier.Cleanup();
			SaveChanges();
		}

		private void OnPlayModeStateChanged(PlayModeStateChange state)
		{
			if (state != PlayModeStateChange.EnteredPlayMode && state != PlayModeStateChange.ExitingEditMode) return;
			updateCounts.Clear();
			lastKnownValuesForCounting.Clear();
			changeHistory.Clear();
			if (currentTabIndex == 1) RefreshTab2ListView();
		}

		// ========== GUI CONSTRUCTION ==========

		public void CreateGUI()
		{
			rootVisualElement.style.flexDirection = FlexDirection.Column;

			// ========== TABS BAR ==========
			var tabs = new Toolbar();
			tabs.AddToClassList("tabsBar");
			rootVisualElement.Add(tabs);

			// ========== STORAGE PATH BAR ==========
			var storagePathBar = new VisualElement
			{
				style =
				{
					flexDirection = FlexDirection.Row,
					alignItems = Align.Center,
					paddingLeft = 8,
					paddingRight = 8,
					paddingTop = 4,
					paddingBottom = 4,
					backgroundColor = new Color(0.18f, 0.18f, 0.18f, 1f),
					borderBottomWidth = 1,
					borderBottomColor = new Color(0.3f, 0.3f, 0.3f, 1f)
				}
			};

			var storageIcon = new Label("Path:") { style = { fontSize = 10, marginRight = 6, color = EPMStyles.SubtleText } };
			storagePathBar.Add(storageIcon);

			var storagePathField = new TextField
			{
				value = PlayerPrefsKeyUtility.GetStoragePath(),
				isReadOnly = true,
				style = { flexGrow = 1, fontSize = 10 }
			};
			storagePathBar.Add(storagePathField);

			monitorStatusLabel = new Label
			{
				style =
				{
					fontSize = 10,
					marginLeft = 8,
					color = new Color(0.4f, 0.85f, 0.4f, 1f)
				}
			};
			UpdateMonitorStatusLabel();
			storagePathBar.Add(monitorStatusLabel);

			rootVisualElement.Add(storagePathBar);

			// ========== MAIN CONTENT CONTAINER ==========
			var mainContentContainer = new VisualElement
			{
				style =
				{
					flexGrow = 1,
					flexDirection = FlexDirection.Column,
					marginBottom = 50 // Reserve space for the 50px-high footer bar
				}
			};
			rootVisualElement.Add(mainContentContainer);

			// --- TAB CONTENT CONTAINERS ---
			var tab2Content = new VisualElement { name = "Tab2Content", style = { flexGrow = 1, display = DisplayStyle.None } };
			mainContentContainer.Add(tab2Content);
			pinTabView = new PinTabView(tab2Content, null);

			var hideSeekTabContent = new VisualElement { name = "HideSeekTabContent", style = { flexGrow = 1, display = DisplayStyle.None } };
			mainContentContainer.Add(hideSeekTabContent);
			hideSeekTabView = new HideSeekTabView(hideSeekTabContent, (newArray) =>
				{
					HidePlayerPrefContains = newArray;
					SaveChanges();
					RefreshCurrentTab();
				})
			{
				HidePlayerPrefContains = HidePlayerPrefContains
			};
			hideSeekTabView.RefreshUI();

			var notificationsTabContent = new VisualElement { name = "NotificationsTabContent", style = { flexGrow = 1, display = DisplayStyle.None } };
			mainContentContainer.Add(notificationsTabContent);
			notificationsTabView = new NotificationsTabView(notificationsTabContent, null)
			{
				OnNotificationToggle = (key, isTracked) =>
					{
						if (isTracked) PlayerPrefChangeNotifier.TrackPlayerPref(key);
						else PlayerPrefChangeNotifier.UntrackPlayerPref(key);
						switch (currentTabIndex)
						{
							case 0: RefreshPlayerPrefsList(); break;
							case 4: RefreshNotificationsTab(); break;
						}
					}
			};

			categoryTabContent = new VisualElement { name = "CategoryTabContent", style = { flexGrow = 1, display = DisplayStyle.None } };
			mainContentContainer.Add(categoryTabContent);
			categoryTabView = new CategoryTabView(categoryTabContent, () => RefreshPlayerPrefsList());

			pinTabView.OnPinToggle = (key, _) =>
				{
					if (!pinnedKeys.Add(key))
					{
						pinnedKeys.Remove(key);
						serializedPinnedKeys.Remove(key);
					}
					else
					{
						serializedPinnedKeys.Add(key);
					}

					SaveChanges();
					RefreshTab2ListView();
				};

			var tab3Content = new VisualElement { name = "Tab3Content", style = { flexGrow = 1, display = DisplayStyle.None } };
			mainContentContainer.Add(tab3Content);
			liveTabView = new LiveTabView(tab3Content, null);

			var tabNames = new List<string> { "All", "Pin", "Live", "Hide & Seek", "Notifications", "Category" };
			var tabButtons = new List<Button>();

			var allTabContent = new VisualElement { name = "AllTabContent", style = { flexGrow = 1, flexDirection = FlexDirection.Column } };
			mainContentContainer.Add(allTabContent);

			var tabContents = new List<VisualElement> { allTabContent, tab2Content, tab3Content, hideSeekTabContent, notificationsTabContent, categoryTabContent };

			for (var i = 0; i < tabNames.Count; i++)
			{
				var tabIdx = i;
				var tabBtn = new Button(() =>
					{
						currentTabIndex = tabIdx;
						foreach (var btn in tabButtons) btn.RemoveFromClassList("selectedTab");
						tabButtons[tabIdx].AddToClassList("selectedTab");
						for (var c = 0; c < tabContents.Count; c++)
							tabContents[c].style.display = (c == tabIdx) ? DisplayStyle.Flex : DisplayStyle.None;
						RefreshCurrentTab();
					}) { text = tabNames[i] };
				tabButtons.Add(tabBtn);
				tabs.Add(tabBtn);
			}

			// Set the initial tab
			if (tabButtons.Count > 0)
			{
				var tabToSelect = Mathf.Clamp(currentTabIndex, 0, tabButtons.Count - 1);
				currentTabIndex = tabToSelect;
				tabButtons[tabToSelect].AddToClassList("selectedTab");
				for (var c = 0; c < tabContents.Count; c++)
					tabContents[c].style.display = (c == tabToSelect) ? DisplayStyle.Flex : DisplayStyle.None;
			}

			// ========== TOOLBAR (search, filter, sort, advanced toggle, actions) ==========
			var headerBar = new Toolbar();
			headerBar.AddToClassList("headerBar");
			allTabContent.Add(headerBar);

			searchField = new ToolbarSearchField();
			headerBar.Add(searchField);

			var typeFilterChoices = new List<string> { "All", "int", "float", "string", "bool", "color", "vector2", "vector3", "vector4", "quaternion", "transform" };
			var typeFilterDropdown = new DropdownField(typeFilterChoices, 0) { style = { width = 90 } };
			headerBar.Add(typeFilterDropdown);

			// Sort button - now actually updates its own arrow when clicked, instead of only
			// changing when you happened to type in the search box (a leftover workaround for
			// the same bug in the original code).
			sortButton = new Button(() =>
				{
					sortOrderIndex = (sortOrderIndex + 1) % 3;
					sortButton.text = GetSortLabel();
					RefreshPlayerPrefsList();
				})
			{
				text = GetSortLabel(),
				tooltip = "Cycle sort: None -> Ascending -> Descending",
				style = { width = 30 }
			};
			headerBar.Add(sortButton);

			var advancedToggle = new Toggle("Advanced")
			{
				value = showAdvancedValues,
				tooltip = "Show advanced types (Bool, Color, Vector, etc.) as one consolidated entry " +
						  "instead of their raw underlying int/float/string components"
			};
			advancedToggle.RegisterValueChangedCallback(evt =>
				{
					showAdvancedValues = evt.newValue;
					RefreshCurrentTab();
				});
			headerBar.Add(advancedToggle);

			var hideSystemToggle = new Toggle("Hide System")
			{
				value = hideSystemPrefs,
				tooltip = "Hide Unity engine internal/default PlayerPrefs (e.g. unity.*, screenmanager resolution, etc.)"
			};
			hideSystemToggle.RegisterValueChangedCallback(evt =>
				{
					hideSystemPrefs = evt.newValue;
					RefreshAllTabs();
				});
			headerBar.Add(hideSystemToggle);

			// Color display mode - Hex / RGBA / Swatch. Affects how "color" type values are
			// shown everywhere (list rows and the detail panel); editing is always done via the
			// native color-wheel field regardless of this setting.
			var colorModeDropdown = new DropdownField(new List<string> { "Hex", "RGBA", "Swatch" }, colorDisplayModeIndex)
			{
				tooltip = "How color PlayerPrefs are displayed as text (the color swatch/picker in the details panel is always shown)",
				style = { width = 80 }
			};
			colorModeDropdown.RegisterValueChangedCallback(evt =>
				{
					colorDisplayModeIndex = colorModeDropdown.index;
					RefreshCurrentTab();
				});
			headerBar.Add(colorModeDropdown);

			var refreshButton = new Button(() =>
				{
					PlayerPrefs.Save();
					RefreshCurrentTab();
				})
			{
				text = "Refresh", tooltip = "Refresh", style = { width = 55 }
			};
			headerBar.Add(refreshButton);

			var deleteAllPrefsButton = new Button(() =>
				{
					var allKeys = storageAccessor?.GetKeys(true) ?? Array.Empty<string>();
					if (allKeys.Length == 0)
					{
						EditorUtility.DisplayDialog("No PlayerPrefs", "There are no PlayerPrefs to delete.", "OK");
						return;
					}

					if (EditorUtility.DisplayDialog("Delete All PlayerPrefs",
													$"Are you sure you want to delete all {allKeys.Length} PlayerPrefs?\n\nThis action cannot be undone.",
													"Delete All", "Cancel"))
					{
						PlayerPrefsManager.DeleteAll();
						RefreshAllTabs();
					}
				}) { text = "Delete All" };
			headerBar.Add(deleteAllPrefsButton);

			var exportPrefsButton = new Button(() =>
												   PlayerPrefsExporter.ExportAllPrefsAsJson(storageAccessor?.GetKeys(true) ?? Array.Empty<string>()))
				{ text = "Export JSON" };
			headerBar.Add(exportPrefsButton);

			var importPrefsButton = new Button(() =>
				{
					PlayerPrefsImporter.ImportAllPrefsFromJson();
					RefreshAllTabs();
				}) { text = "Import JSON" };
			headerBar.Add(importPrefsButton);

			// ========== SPLIT VIEW (list + details) ==========
			var splitView = new TwoPaneSplitView(0, 350, TwoPaneSplitViewOrientation.Horizontal)
			{
				style = { flexGrow = 1, flexShrink = 1 }
			};
			allTabContent.Add(splitView);

			leftPane = new ListView
			{
				selectionType = SelectionType.Single,
				fixedItemHeight = EPMStyles.RowHeight,
				style = { flexGrow = 1, flexShrink = 1, minHeight = 0 }
			};
			splitView.Add(leftPane);

			BuildLeftPane();
			BuildDetailsPanel(splitView);

			searchField.RegisterValueChangedCallback(evt => RefreshPlayerPrefsList(evt.newValue));
			typeFilterDropdown.RegisterValueChangedCallback(evt =>
				{
					selectedTypeFilter = evt.newValue;
					RefreshPlayerPrefsList(searchField.value);
				});

			BuildFooterBar();

			// Initial refresh of whichever tab is selected
			RefreshCurrentTab();
		}

		private void BuildLeftPane()
		{
			leftPane.makeItem = () =>
				{
					var row = new VisualElement
					{
						style =
						{
							flexDirection = FlexDirection.Row,
							alignItems = Align.Center,
							height = EPMStyles.RowHeight,
							paddingLeft = 8,
							paddingRight = 8
						}
					};

					var swatch = new VisualElement
					{
						name = "colorSwatch",
						style =
						{
							width = 14,
							height = 14,
							marginRight = 8,
							flexShrink = 0,
							borderTopLeftRadius = 3,
							borderTopRightRadius = 3,
							borderBottomLeftRadius = 3,
							borderBottomRightRadius = 3,
							borderTopWidth = 1,
							borderBottomWidth = 1,
							borderLeftWidth = 1,
							borderRightWidth = 1,
							borderTopColor = EPMStyles.RowBorder,
							borderBottomColor = EPMStyles.RowBorder,
							borderLeftColor = EPMStyles.RowBorder,
							borderRightColor = EPMStyles.RowBorder,
							display = DisplayStyle.None
						}
					};
					row.Add(swatch);

					var label = new Label
					{
						name = "keyLabel",
						style = { unityTextAlign = TextAnchor.MiddleLeft, fontSize = 12, flexGrow = 1, minWidth = 100 }
					};
					row.Add(label);

					var categoryDropdown = new DropdownField { name = "categoryDropdown", style = { width = 120, marginLeft = 8 } };
					row.Add(categoryDropdown);

					return row;
				};

			leftPane.bindItem = (item, index) =>
				{
					var row = item;
					var swatch = row.Q<VisualElement>("colorSwatch");
					var label = row.Q<Label>("keyLabel");
					var dropdown = row.Q<DropdownField>("categoryDropdown");

					if (index >= playerPrefKeys.Count) return;

					var key = playerPrefKeys[index];
					label.text = key;
					row.style.backgroundColor = EPMStyles.GetZebraColor(index);

					var entryType = index < allTabEntries.Count ? allTabEntries[index].type : "";
					if (entryType == "color")
					{
						swatch.style.display = DisplayStyle.Flex;
						swatch.style.backgroundColor = PlayerPrefsManager.GetColor(key, Color.white);
					}
					else
					{
						swatch.style.display = DisplayStyle.None;
					}

					var choices = new List<string>(availableCategories) { "Add New..." };
					dropdown.choices = choices;

					var currentCategory = prefCategories.GetValueOrDefault(key, "UnCategorized");
					dropdown.SetValueWithoutNotify(currentCategory);

					if (dropdown.userData is EventCallback<ChangeEvent<string>> previousCallback)
						dropdown.UnregisterValueChangedCallback(previousCallback);

					EventCallback<ChangeEvent<string>> callback = evt =>
						{
							if (evt.newValue == "Add New...")
							{
								dropdown.SetValueWithoutNotify(evt.previousValue);
								TextInputDialog.Show("New Category", "Enter name for new category:", "", newCat =>
									{
										if (string.IsNullOrEmpty(newCat) || newCat == "Add New...") return;
										if (!availableCategories.Contains(newCat))
											availableCategories.Add(newCat);
										prefCategories[key] = newCat;
										SaveChanges();
										RefreshPlayerPrefsList();
									});
							}
							else
							{
								prefCategories[key] = evt.newValue;
								SaveChanges();
							}
						};
					dropdown.userData = callback;
					dropdown.RegisterValueChangedCallback(callback);
				};

			leftPane.selectionChanged += (_) =>
				{
					var idx = leftPane.selectedIndex;
					if (idx >= 0 && idx < playerPrefKeys.Count)
					{
						lastSelectedKey = playerPrefKeys[idx];
						UpdateDetailsPanel(lastSelectedKey);
					}
					else
					{
						lastSelectedKey = "";
						ClearDetailsPanel();
					}
				};
		}

		private void BuildDetailsPanel(VisualElement splitView)
		{
			var rightPane = new VisualElement();
			splitView.Add(rightPane);

			var detailsBox = new Box();
			rightPane.Add(detailsBox);

			detailsBox.Add(new Label("PlayerPref Key:"));
			keyField = new TextField { isReadOnly = true };
			keyField.SetEnabled(false);
			detailsBox.Add(keyField);

			detailsBox.Add(new Label("Type:"));
			typeField = new TextField { isReadOnly = true };
			typeField.SetEnabled(false);
			detailsBox.Add(typeField);

			detailsBox.Add(new Label("Value:"));
			valueField = new TextField { isReadOnly = true };
			valueField.SetEnabled(false);
			detailsBox.Add(valueField);

			colorField = new ColorField
			{
				showAlpha = true,
				style = { display = DisplayStyle.None, marginTop = 4 },
				tooltip = "Click the swatch to open the color wheel"
			};
			colorField.SetEnabled(false);
			detailsBox.Add(colorField);

			var hint = new Label("Vectors/quaternions can be edited as \"x,y,z\" or \"x,y,z,w\". Colors are edited with the swatch above.")
			{
				style = { fontSize = 10, color = EPMStyles.SubtleText, whiteSpace = WhiteSpace.Normal, marginTop = 4, marginBottom = 4 }
			};
			detailsBox.Add(hint);

			var buttonRow = new VisualElement { style = { flexDirection = FlexDirection.Row } };
			editButton = new Button { text = "Edit" };
			saveButton = new Button { text = "Save" };
			cancelButton = new Button { text = "Cancel" };
			deleteButton = new Button { text = "Delete" };
			buttonRow.Add(editButton);
			buttonRow.Add(saveButton);
			buttonRow.Add(cancelButton);
			buttonRow.Add(deleteButton);
			detailsBox.Add(buttonRow);

			var copyRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 4 } };
			var copyKeyButton = new Button(() => GUIUtility.systemCopyBuffer = keyField.value) { text = "Copy Key", tooltip = "Copy the key name to the clipboard" };
			var copyValueButton = new Button(() => GUIUtility.systemCopyBuffer = valueField.value) { text = "Copy Value", tooltip = "Copy the displayed value to the clipboard" };
			copyRow.Add(copyKeyButton);
			copyRow.Add(copyValueButton);
			detailsBox.Add(copyRow);

			editButton.clicked += () =>
				{
					EnableEditControls();
					originalTextValue = valueField.value;
					originalColorValue = colorField.value;
				};

			saveButton.clicked += () =>
				{
					var idx = leftPane.selectedIndex;
					if (idx >= 0 && idx < playerPrefKeys.Count)
					{
						var userKey = playerPrefKeys[idx];
						if (TrySaveDetailValue(userKey, typeField.value))
						{
							lastUpdatedTimes[showAdvancedValues ? PlayerPrefsManager.GetTrackingKey(userKey) : userKey] = NowStamp();
							SaveChanges();
							PlayerPrefs.Save();
						}

						RefreshAllTabs();
						if (playerPrefKeys.Contains(userKey))
							leftPane.selectedIndex = playerPrefKeys.IndexOf(userKey);
					}

					ResetEditControls();
				};

			cancelButton.clicked += () =>
				{
					valueField.value = originalTextValue;
					colorField.SetValueWithoutNotify(originalColorValue);
					ResetEditControls();
				};

			deleteButton.clicked += () =>
				{
					var idx = leftPane.selectedIndex;
					if (idx >= 0 && idx < playerPrefKeys.Count)
					{
						var userKey = playerPrefKeys[idx];
						if (EditorUtility.DisplayDialog("Delete PlayerPref",
														$"Are you sure you want to delete the PlayerPref '{userKey}'?\n\nThis action cannot be undone.",
														"Delete", "Cancel"))
						{
							PlayerPrefsManager.DeleteKey(userKey);
							PlayerPrefs.Save();
							RefreshAllTabs();
						}
					}

					ClearDetailsPanel();
					ResetEditControls();
				};

			ResetEditControls();
		}

		private bool TrySaveDetailValue(string userKey, string type)
		{
			try
			{
				switch (type)
				{
					case "int":
					{
						if (!int.TryParse(valueField.value, out var i)) return false;
						if (PlayerPrefs.GetInt(userKey, int.MinValue) == i) return false;
						PlayerPrefs.SetInt(userKey, i);
						return true;
					}
					case "float":
					{
						if (!float.TryParse(valueField.value, NumberStyles.Float, CultureInfo.InvariantCulture, out var f)) return false;
						if (Math.Abs(PlayerPrefs.GetFloat(userKey, float.MinValue) - f) <= 0.0001f) return false;
						PlayerPrefs.SetFloat(userKey, f);
						return true;
					}
					case "string":
					{
						if (PlayerPrefs.GetString(userKey, "__NULL__") == valueField.value) return false;
						PlayerPrefs.SetString(userKey, valueField.value);
						return true;
					}
					case "bool":
					{
						if (!bool.TryParse(valueField.value, out var b)) return false;
						PlayerPrefsManager.SetBool(userKey, b);
						return true;
					}
					case "color":
					{
						PlayerPrefsManager.SetColor(userKey, colorField.value);
						return true;
					}
					case "vector2":
					{
						var v = ParseVector(valueField.value, 2);
						PlayerPrefsManager.SetVector2(userKey, new Vector2(v[0], v[1]));
						return true;
					}
					case "vector3":
					{
						var v = ParseVector(valueField.value, 3);
						PlayerPrefsManager.SetVector3(userKey, new Vector3(v[0], v[1], v[2]));
						return true;
					}
					case "vector4":
					{
						var v = ParseVector(valueField.value, 4);
						PlayerPrefsManager.SetVector4(userKey, new Vector4(v[0], v[1], v[2], v[3]));
						return true;
					}
					case "quaternion":
					{
						var v = ParseVector(valueField.value, 4);
						PlayerPrefsManager.SetQuaternion(userKey, new Quaternion(v[0], v[1], v[2], v[3]));
						return true;
					}
					default:
						// "transform" isn't edited through this text field - too much state to
						// parse reliably from a single line; use the scene/Transform APIs instead.
						return false;
				}
			}
			catch
			{
				return false;
			}
		}

		private void ResetEditControls()
		{
			var type = typeField.value;
			editButton.SetEnabled(!string.IsNullOrEmpty(type) && type != "transform");
			saveButton.SetEnabled(false);
			cancelButton.SetEnabled(false);
			valueField.SetEnabled(false);
			colorField.SetEnabled(false);
		}

		private void EnableEditControls()
		{
			editButton.SetEnabled(false);
			saveButton.SetEnabled(true);
			cancelButton.SetEnabled(true);
			valueField.SetEnabled(typeField.value != "color" && typeField.value != "transform");
			colorField.SetEnabled(typeField.value == "color");
		}

		private void BuildFooterBar()
		{
			var footerBar = new VisualElement
			{
				style =
				{
					flexDirection = FlexDirection.Row,
					alignItems = Align.Center,
					paddingTop = 8,
					paddingBottom = 8,
					paddingLeft = 12,
					paddingRight = 12,
					backgroundColor = EPMStyles.FooterBackground,
					position = Position.Absolute,
					bottom = 0,
					left = 0,
					right = 0,
					height = 50
				}
			};
			rootVisualElement.Add(footerBar);

			footerBar.Add(new Label("Add New PlayerPref") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginRight = 16 } });

			footerBar.Add(new Label("Key") { style = { marginRight = 4 } });
			var newPrefKeyField = new TextField { style = { width = 120, marginRight = 16 } };
			footerBar.Add(newPrefKeyField);

			footerBar.Add(new Label("Type") { style = { marginRight = 4 } });
			var newPrefTypes = new List<string> { "int", "float", "string", "bool", "color", "vector2", "vector3", "vector4", "quaternion" };
			var newPrefTypeDropdown = new DropdownField(newPrefTypes, 0) { style = { width = 90, marginRight = 16 } };
			footerBar.Add(newPrefTypeDropdown);

			footerBar.Add(new Label("Value") { style = { marginRight = 4 } });
			var newPrefValueField = new TextField { style = { width = 120, marginRight = 16 } };
			footerBar.Add(newPrefValueField);

			var newPrefSaveButton = new Button(() =>
					{
						var key = newPrefKeyField.value;
						var type = newPrefTypeDropdown.value;
						var value = newPrefValueField.value;
						if (string.IsNullOrEmpty(key)) return;

						if (PlayerPrefsManager.HasKey(key) &&
							!EditorUtility.DisplayDialog("Key Already Exists",
														 $"A PlayerPref named '{key}' already exists. Overwrite it?",
														 "Overwrite", "Cancel"))
						{
							return;
						}

						switch (type)
						{
							case "int":
								if (int.TryParse(value, out var i)) PlayerPrefsManager.SetInt(key, i);
								break;
							case "float":
								if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var f)) PlayerPrefsManager.SetFloat(key, f);
								break;
							case "string":
								PlayerPrefsManager.SetString(key, value);
								break;
							case "bool":
								PlayerPrefsManager.SetBool(key, value.Trim().ToLower() is "true" or "1");
								break;
							case "color":
								if (ColorUtility.TryParseHtmlString(value.StartsWith("#") ? value : "#" + value, out var c))
									PlayerPrefsManager.SetColor(key, c);
								break;
							case "vector2":
								var v2 = ParseVector(value, 2);
								PlayerPrefsManager.SetVector2(key, new Vector2(v2[0], v2[1]));
								break;
							case "vector3":
								var v3 = ParseVector(value, 3);
								PlayerPrefsManager.SetVector3(key, new Vector3(v3[0], v3[1], v3[2]));
								break;
							case "vector4":
								var v4 = ParseVector(value, 4);
								PlayerPrefsManager.SetVector4(key, new Vector4(v4[0], v4[1], v4[2], v4[3]));
								break;
							case "quaternion":
								var q = ParseVector(value, 4);
								PlayerPrefsManager.SetQuaternion(key, new Quaternion(q[0], q[1], q[2], q[3]));
								break;
						}

						lastUpdatedTimes[key] = NowStamp();
						SaveChanges();
						PlayerPrefs.Save();

						RefreshAllTabs();
						newPrefKeyField.value = "";
						newPrefTypeDropdown.index = 0;
						newPrefValueField.value = "";
					})
				{ text = "Add PlayerPref", style = { marginRight = 8, width = 110 } };
			footerBar.Add(newPrefSaveButton);

			var countLabel = new Label("") { name = "countLabel", style = { marginLeft = 8, color = EPMStyles.SubtleText, fontSize = 10 } };
			footerBar.Add(countLabel);
		}

		private static float[] ParseVector(string value, int components)
		{
			var result = new float[components];
			var cleaned = value.Trim('(', ')', ' ');
			var parts = cleaned.Split(',');
			for (var i = 0; i < components && i < parts.Length; i++)
			{
				if (float.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
					result[i] = v;
			}

			return result;
		}

		private string GetSortLabel()
		{
			return sortOrderIndex switch
			{
				1 => "A-Z",
				2 => "Z-A",
				_ => "--"
			};
		}

		private string FormatColorForDisplay(string key)
		{
			var c = PlayerPrefsManager.GetColor(key, Color.white);
			return (ColorDisplayMode)colorDisplayModeIndex switch
			{
				ColorDisplayMode.Rgba => $"RGBA({c.r:F2}, {c.g:F2}, {c.b:F2}, {c.a:F2})",
				_                     => "#" + ColorUtility.ToHtmlStringRGBA(c)
			};
		}

		private void UpdateDetailsPanel(string userKey)
		{
			keyField.value = userKey;

			if (!PlayerPrefsManager.TryResolveDisplayEntry(userKey, showAdvancedValues, out var type, out var rawValue))
			{
				type = "";
				rawValue = "";
			}

			typeField.value = type;
			valueField.value = type == "color" ? FormatColorForDisplay(userKey) : rawValue;

			var isColor = type == "color";
			colorField.style.display = isColor ? DisplayStyle.Flex : DisplayStyle.None;
			if (isColor) colorField.SetValueWithoutNotify(PlayerPrefsManager.GetColor(userKey, Color.white));

			ResetEditControls();
		}

		private void ClearDetailsPanel()
		{
			keyField.value = "";
			typeField.value = "";
			valueField.value = "";
			colorField.style.display = DisplayStyle.None;
			ResetEditControls();
		}

		// ========== REFRESH METHODS ==========

		private void RefreshCurrentTab()
		{
			switch (currentTabIndex)
			{
				case 0: RefreshPlayerPrefsList(); break;
				case 1: RefreshTab2ListView(); break;
				case 2: RefreshTab3ListView(); break;
				case 3: RefreshHideSeekTabView(); break;
				case 4: RefreshNotificationsTab(); break;
				case 5: RefreshCategoryTabView(); break;
			}
		}

		private void RefreshAllTabs()
		{
			RefreshPlayerPrefsList();
			RefreshTab2ListView();
			RefreshTab3ListView();
			RefreshNotificationsTab();
			RefreshCategoryTabView();
		}

		/// <summary>
		/// Resolves every raw storage key into (key, type, value), applying the Hide System and
		/// Hide &amp; Seek filters. This is the single place all five tabs get their data from, so
		/// they all agree on what counts as an advanced type and none of them accidentally show
		/// internal _ept metadata/component keys as if they were real prefs.
		/// </summary>
		private List<(string key, string type, string value)> BuildResolvedEntries(string hideSeekTabName)
		{
			var rawKeys = storageAccessor?.GetKeys(false) ?? Array.Empty<string>();
			var result = new List<(string, string, string)>(rawKeys.Length);

			foreach (var raw in rawKeys)
			{
				if (hideSystemPrefs && PlayerPrefsKeyUtility.IsSystemKey(raw)) continue;
				if (!PlayerPrefsManager.TryResolveDisplayEntry(raw, showAdvancedValues, out var type, out var value)) continue;
				if (HidePlayerPrefContains is { Length: > 0 } && hideSeekTabView != null && hideSeekTabView.ShouldHideKey(raw, hideSeekTabName)) continue;

				if (type == "color") value = FormatColorForDisplay(raw);
				result.Add((raw, type, value));
			}

			return result;
		}

		private void RefreshPlayerPrefsList(string search = "")
		{
			var entries = BuildResolvedEntries("All");

			var searchText = string.IsNullOrEmpty(search) && searchField != null ? searchField.value : search;
			if (!string.IsNullOrEmpty(searchText))
				entries = entries.Where(e => e.key.ToLower().Contains(searchText.ToLower())).ToList();

			if (selectedTypeFilter != "All")
				entries = entries.Where(e => e.type == selectedTypeFilter).ToList();

			entries = sortOrderIndex switch
			{
				1 => entries.OrderBy(e => e.key, StringComparer.OrdinalIgnoreCase).ToList(),
				2 => entries.OrderByDescending(e => e.key, StringComparer.OrdinalIgnoreCase).ToList(),
				_ => entries
			};

			allTabEntries = entries;
			playerPrefKeys = entries.Select(e => e.key).ToList();

			leftPane.itemsSource = playerPrefKeys;
			leftPane.Rebuild();
			// One-tick deferred rebuild fixes intermittent last-row clipping when this tab
			// becomes visible again after being display:none (UI Toolkit can mis-measure right
			// after a hidden ListView is shown, before layout has fully settled).
			leftPane.schedule.Execute(() => leftPane.Rebuild()).ExecuteLater(0);

			var countLabel = rootVisualElement.Q<Label>("countLabel");
			if (countLabel != null) countLabel.text = $"{playerPrefKeys.Count} prefs";

			if (!string.IsNullOrEmpty(lastSelectedKey) && playerPrefKeys.Contains(lastSelectedKey))
			{
				leftPane.selectedIndex = playerPrefKeys.IndexOf(lastSelectedKey);
				UpdateDetailsPanel(lastSelectedKey);
			}
			else if (playerPrefKeys.Count > 0)
			{
				leftPane.selectedIndex = 0;
				lastSelectedKey = playerPrefKeys[0];
				UpdateDetailsPanel(playerPrefKeys[0]);
			}
			else
			{
				lastSelectedKey = "";
				ClearDetailsPanel();
			}
		}

		private void RefreshTab2ListView()
		{
			var entries = BuildResolvedEntries("Pin");

			var items = entries
						.Select(e => (e.key, e.type, e.value, pinned: pinnedKeys.Contains(e.key), updateCount: updateCounts.GetValueOrDefault(e.key, 0)))
						.OrderByDescending(e => e.pinned)
						.ThenBy(e => e.key, StringComparer.OrdinalIgnoreCase)
						.ToList();

			pinTabView.SetChangeHistory(changeHistory);
			pinTabView.Refresh(items);
		}

		private void RefreshTab3ListView()
		{
			var entries = BuildResolvedEntries("Live");

			var items = entries
						.Select(e => (e.key, e.type, e.value,
									  lastUpdated: lastUpdatedTimes.TryGetValue(e.key, out var t) ? t : NowStamp()))
						.ToList();

			items.Sort((a, b) => DateTime.Parse(b.lastUpdated).CompareTo(DateTime.Parse(a.lastUpdated)));
			liveTabView.Refresh(items);
		}

		private void RefreshHideSeekTabView()
		{
			var rawKeys = storageAccessor?.GetKeys(false) ?? Array.Empty<string>();
			var allKeys = hideSystemPrefs
							  ? rawKeys.Where(k => !PlayerPrefsKeyUtility.IsSystemKey(k)).ToList()
							  : rawKeys.ToList();

			hideSeekTabView.HidePlayerPrefContains = HidePlayerPrefContains;
			hideSeekTabView.RefreshUI();
			HideSeekTabView.Refresh(allKeys);
		}

		private void RefreshNotificationsTab()
		{
			var entries = BuildResolvedEntries("Notifications");

			var items = entries
						.Select(e => (e.key, e.type, e.value, isTracked: PlayerPrefChangeNotifier.IsTracked(e.key)))
						.OrderByDescending(e => e.isTracked)
						.ThenBy(e => e.key, StringComparer.OrdinalIgnoreCase)
						.ToList();

			notificationsTabView.Refresh(items);
		}

		private void RefreshCategoryTabView()
		{
			if (categoryTabView == null) return;
			var entries = BuildResolvedEntries("All");
			categoryTabView.Refresh(availableCategories, prefCategories, entries);
		}

		// ========== POLLING & LIFECYCLE ==========

		private void PollPrefs()
		{
			var elapsed = EditorApplication.timeSinceStartup - lastCheckTime;
			var forceRefresh = externalChangeDetected;
			if (elapsed <= 0.5 && !forceRefresh) return;

			lastCheckTime = EditorApplication.timeSinceStartup;
			externalChangeDetected = false;

			var rawKeys = storageAccessor?.GetKeys(true) ?? Array.Empty<string>();
			currentPlayerPrefs = new HashSet<string>(rawKeys);

			var trackedKeysToRemove = lastKnownValues.Keys.Where(k => !PlayerPrefsManager.HasKey(k) && !PlayerPrefs.HasKey(k)).ToList();
			foreach (var key in trackedKeysToRemove)
			{
				lastKnownValues.Remove(key);
				lastUpdatedTimes.Remove(key);
			}

			var anyValueChanged = false;
			var touchedTrackingKeys = new HashSet<string>();

			foreach (var rawKey in rawKeys)
			{
				var trackingKey = showAdvancedValues ? PlayerPrefsManager.GetTrackingKey(rawKey) : rawKey;
				if (!touchedTrackingKeys.Add(trackingKey)) continue;

				if (!PlayerPrefsManager.TryResolveDisplayEntry(trackingKey, showAdvancedValues, out _, out var value)) continue;

				if (!lastKnownValues.TryGetValue(trackingKey, out var previous))
				{
					lastKnownValues[trackingKey] = value;
					lastUpdatedTimes[trackingKey] = NowStamp();
					anyValueChanged = true;
					lastKnownValuesForCounting[trackingKey] = value;
					updateCounts.TryAdd(trackingKey, 0);
					continue;
				}

				if (previous == value) continue;

				lastKnownValues[trackingKey] = value;
				lastUpdatedTimes[trackingKey] = NowStamp();
				anyValueChanged = true;

				if (lastKnownValuesForCounting.TryGetValue(trackingKey, out var countedValue) && countedValue == value) continue;

				lastKnownValuesForCounting[trackingKey] = value;
				updateCounts[trackingKey] = updateCounts.GetValueOrDefault(trackingKey, 0) + 1;

				if (!changeHistory.TryGetValue(trackingKey, out var history))
				{
					history = new List<(string, string)>();
					changeHistory[trackingKey] = history;
				}

				history.Add((value, DateTime.Now.ToString("HH:mm:ss")));
				if (history.Count > MAX_HISTORY_ENTRIES) history.RemoveAt(0);
			}

			if (rawKeys.Length != lastPrefsCount || anyValueChanged || forceRefresh)
			{
				RefreshCurrentTab();
				UpdateMonitorStatusLabel();
				lastPrefsCount = rawKeys.Length;
				SaveChanges();
			}
		}

		private void UpdateMonitorStatusLabel()
		{
			if (monitorStatusLabel == null) return;
			var monitoring = storageAccessor?.IsMonitoring() ?? false;
			monitorStatusLabel.text = monitoring ? "live" : "not monitoring";
			monitorStatusLabel.style.color = monitoring ? new Color(0.4f, 0.85f, 0.4f, 1f) : EPMStyles.SubtleText;
		}

		private static string NowStamp() => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

		private void SaveChanges()
		{
			categoryKeys = prefCategories.Keys.ToList();
			categoryValues = prefCategories.Values.ToList();
			lastUpdatedKeys = lastUpdatedTimes.Keys.ToList();
			lastUpdatedValues = lastUpdatedTimes.Values.ToList();
			EditorUtility.SetDirty(this);
		}
	}
}