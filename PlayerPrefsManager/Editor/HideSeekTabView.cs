using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elinis.PlayerPrefsManager.Editors
{
	[Serializable]
	public class HidePlayerPrefItem
	{
		public string containsString = string.Empty;
		public string[] exceptions = Array.Empty<string>();
		public bool hideFromAll = true;
		public bool hideFromPin = true;
		public bool hideFromLive = true;
	}

	public class HideSeekTabView
	{
		private readonly VisualElement root;
		public HidePlayerPrefItem[] HidePlayerPrefContains = Array.Empty<HidePlayerPrefItem>();
		private readonly Action<HidePlayerPrefItem[]> onArrayChanged;

		public HideSeekTabView(VisualElement parent, Action<HidePlayerPrefItem[]> onArrayChanged)
		{
			root = parent;
			this.onArrayChanged = onArrayChanged;

			HidePlayerPrefContains ??= Array.Empty<HidePlayerPrefItem>();

			BuildUI();
		}

		private void BuildUI()
		{
			root.Clear();
			root.style.flexGrow = 1;
			root.style.flexDirection = FlexDirection.Column;

			var titleLabel = new Label("Hide & Seek — PlayerPref Filter Settings")
			{
				style =
				{
					unityFontStyleAndWeight = FontStyle.Bold,
					fontSize = 16,
					marginBottom = 10,
					marginTop = 10,
					flexShrink = 0
				}
			};
			root.Add(titleLabel);

			var descLabel = new Label("Add strings below. PlayerPrefs containing these strings will be hidden from selected tabs. Use exceptions to exclude specific PlayerPrefs.")
			{
				style =
				{
					fontSize = 12,
					color = EPMStyles.SubtleText,
					marginBottom = 15,
					flexShrink = 0,
					whiteSpace = WhiteSpace.Normal
				}
			};
			root.Add(descLabel);

			var scrollView = new ScrollView(ScrollViewMode.Vertical)
			{
				style =
				{
					flexGrow = 1,
					flexShrink = 1
				}
			};

			var arrayContainer = new VisualElement
			{
				style =
				{
					flexDirection = FlexDirection.Column,
					flexGrow = 1,
					flexShrink = 0
				}
			};

			scrollView.Add(arrayContainer);
			root.Add(scrollView);

			var buttonContainer = new VisualElement
			{
				style =
				{
					flexDirection = FlexDirection.Row,
					marginTop = 10,
					marginBottom = 10,
					flexShrink = 0
				}
			};

			var addButton = new Button(() =>
				{
					var newArray = new HidePlayerPrefItem[HidePlayerPrefContains.Length + 1];
					Array.Copy(HidePlayerPrefContains, newArray, HidePlayerPrefContains.Length);
					newArray[HidePlayerPrefContains.Length] = new HidePlayerPrefItem();
					HidePlayerPrefContains = newArray;
					onArrayChanged?.Invoke(HidePlayerPrefContains);
					EditorApplication.delayCall += () => RefreshArrayUI(arrayContainer);
				})
			{
				text = "Add Hide Filter",
				style =
				{
					width = 120,
					marginRight = 10
				}
			};
			buttonContainer.Add(addButton);

			var clearButton = new Button(() =>
				{
					HidePlayerPrefContains = Array.Empty<HidePlayerPrefItem>();
					onArrayChanged?.Invoke(HidePlayerPrefContains);
					EditorApplication.delayCall += () => RefreshArrayUI(arrayContainer);
				})
			{
				text = "Clear All Filters",
				style =
				{
					width = 120,
					backgroundColor = EPMStyles.DangerBackground
				}
			};
			buttonContainer.Add(clearButton);

			root.Add(buttonContainer);
			RefreshArrayUI(arrayContainer);
		}

		private void RefreshArrayUI(VisualElement arrayContainer)
		{
			if (arrayContainer == null) return;

			while (arrayContainer.childCount > 0)
				arrayContainer.RemoveAt(0);

			arrayContainer.MarkDirtyRepaint();

			for (var i = 0; i < HidePlayerPrefContains.Length; i++)
			{
				var item = HidePlayerPrefContains[i];
				var index = i;

				var itemContainer = new VisualElement
				{
					style =
					{
						marginBottom = 10,
						paddingLeft = 15,
						paddingRight = 15,
						paddingTop = 15,
						paddingBottom = 15,
						backgroundColor = EPMStyles.PanelBackground,
						borderTopLeftRadius = 5,
						borderTopRightRadius = 5,
						borderBottomLeftRadius = 5,
						borderBottomRightRadius = 5,
						flexShrink = 0
					}
				};

				var headerRow = new VisualElement
				{
					style =
					{
						flexDirection = FlexDirection.Row,
						alignItems = Align.Center,
						marginBottom = 8,
						justifyContent = Justify.SpaceBetween,
						flexShrink = 0
					}
				};

				var indexLabel = new Label($"Filter {i + 1}:")
				{
					style =
					{
						unityFontStyleAndWeight = FontStyle.Bold
					}
				};
				headerRow.Add(indexLabel);

				var removeButton = new Button(() =>
					{
						var newArray = new HidePlayerPrefItem[HidePlayerPrefContains.Length - 1];
						var newIndex = 0;
						for (var j = 0; j < HidePlayerPrefContains.Length; j++)
						{
							if (j != index) newArray[newIndex++] = HidePlayerPrefContains[j];
						}

						HidePlayerPrefContains = newArray;
						onArrayChanged?.Invoke(HidePlayerPrefContains);
						EditorApplication.delayCall += () => RefreshArrayUI(arrayContainer);
					})
				{
					text = "Remove",
					style =
					{
						width = 80,
						height = 22,
						backgroundColor = EPMStyles.DangerBackground,
						color = Color.white,
						flexShrink = 0,
						unityFontStyleAndWeight = FontStyle.Bold
					}
				};
				headerRow.Add(removeButton);
				itemContainer.Add(headerRow);

				var containsField = new TextField("Contains String:")
				{
					style =
					{
						marginBottom = 8,
						flexShrink = 0
					}
				};
				containsField.labelElement.style.marginRight = 5;
				containsField.labelElement.style.minWidth = 100;
				containsField.value = item.containsString;
				containsField.RegisterValueChangedCallback(evt =>
					{
						HidePlayerPrefContains[index].containsString = evt.newValue;
						onArrayChanged?.Invoke(HidePlayerPrefContains);
					});
				itemContainer.Add(containsField);

				var tabRow = new VisualElement
				{
					style =
					{
						flexDirection = FlexDirection.Row,
						alignItems = Align.Center,
						marginBottom = 8,
						flexShrink = 0,
						flexWrap = Wrap.NoWrap
					}
				};

				var tabLabel = new Label("Hide from tabs:")
				{
					style =
					{
						width = 100
					}
				};
				tabRow.Add(tabLabel);

				AddToggle(tabRow, "All", item.hideFromAll, (val) =>
					{
						HidePlayerPrefContains[index].hideFromAll = val;
						onArrayChanged?.Invoke(HidePlayerPrefContains);
					});
				AddToggle(tabRow, "Pin", item.hideFromPin, (val) =>
					{
						HidePlayerPrefContains[index].hideFromPin = val;
						onArrayChanged?.Invoke(HidePlayerPrefContains);
					});
				AddToggle(tabRow, "Live", item.hideFromLive, (val) =>
					{
						HidePlayerPrefContains[index].hideFromLive = val;
						onArrayChanged?.Invoke(HidePlayerPrefContains);
					});

				itemContainer.Add(tabRow);

				// Exceptions section
				var exceptionsLabel = new Label("Exceptions (exact matches that won't be hidden):")
				{
					style =
					{
						unityFontStyleAndWeight = FontStyle.Bold,
						marginBottom = 5,
						marginTop = 5,
						flexShrink = 0
					}
				};
				itemContainer.Add(exceptionsLabel);

				var exceptionsContainer = new VisualElement
				{
					style =
					{
						marginLeft = 10,
						marginBottom = 5,
						flexDirection = FlexDirection.Column,
						flexShrink = 0
					}
				};
				itemContainer.Add(exceptionsContainer);

				var addExceptionButton = new Button(() =>
					{
						var newExceptions = new string[item.exceptions.Length + 1];
						Array.Copy(item.exceptions, newExceptions, item.exceptions.Length);
						newExceptions[item.exceptions.Length] = "";
						HidePlayerPrefContains[index].exceptions = newExceptions;
						onArrayChanged?.Invoke(HidePlayerPrefContains);
						EditorApplication.delayCall += () => RefreshArrayUI(arrayContainer);
					})
				{
					text = "Add Exception",
					style =
					{
						width = 120,
						marginBottom = 8,
						marginLeft = 10
					}
				};
				itemContainer.Add(addExceptionButton);

				for (var j = 0; j < item.exceptions.Length; j++)
				{
					var exceptionRow = new VisualElement
					{
						style =
						{
							flexDirection = FlexDirection.Row,
							alignItems = Align.Center,
							marginBottom = 5,
							marginLeft = 10,
							flexShrink = 0,
							flexWrap = Wrap.NoWrap
						}
					};

					var exceptionLabel = new Label($"Exception {j + 1}:")
					{
						style =
						{
							width = 80,
							marginRight = 5
						}
					};
					exceptionRow.Add(exceptionLabel);

					var exceptionField = new TextField
					{
						style =
						{
							flexGrow = 1,
							marginRight = 5,
							maxWidth = 200,
							minWidth = 120
						},
						value = item.exceptions[j]
					};

					var exceptionIndex = j;
					exceptionField.RegisterValueChangedCallback(evt =>
						{
							HidePlayerPrefContains[index].exceptions[exceptionIndex] = evt.newValue;
							onArrayChanged?.Invoke(HidePlayerPrefContains);
						});
					exceptionRow.Add(exceptionField);

					var removeExceptionButton = new Button(() =>
						{
							var newExceptions = new string[item.exceptions.Length - 1];
							var newExceptionIndex = 0;
							for (var k = 0; k < item.exceptions.Length; k++)
							{
								if (k != exceptionIndex) newExceptions[newExceptionIndex++] = item.exceptions[k];
							}

							HidePlayerPrefContains[index].exceptions = newExceptions;
							onArrayChanged?.Invoke(HidePlayerPrefContains);
							EditorApplication.delayCall += () => RefreshArrayUI(arrayContainer);
						})
					{
						text = "Remove",
						style =
						{
							width = 70,
							height = 20,
							backgroundColor = EPMStyles.DangerBackground,
							color = Color.white,
							marginLeft = 0,
							flexShrink = 0,
							unityFontStyleAndWeight = FontStyle.Bold
						}
					};
					exceptionRow.Add(removeExceptionButton);
					exceptionsContainer.Add(exceptionRow);
				}

				if (item.exceptions.Length == 0)
				{
					var noExceptionsLabel = new Label("No exceptions set.")
					{
						style =
						{
							color = EPMStyles.SubtleText,
							unityFontStyleAndWeight = FontStyle.Italic,
							marginLeft = 10
						}
					};
					exceptionsContainer.Add(noExceptionsLabel);
				}

				arrayContainer.Add(itemContainer);
			}

			if (HidePlayerPrefContains.Length != 0) return;
			var emptyLabel = new Label("No hide filters set. PlayerPrefs will be visible in all tabs.")
			{
				style =
				{
					color = EPMStyles.SubtleText,
					unityFontStyleAndWeight = FontStyle.Italic
				}
			};
			arrayContainer.Add(emptyLabel);
		}

		private static void AddToggle(VisualElement parent, string label, bool value, Action<bool> onChange)
		{
			var container = new VisualElement
			{
				style =
				{
					flexDirection = FlexDirection.Row,
					alignItems = Align.Center,
					marginRight = 10
				}
			};

			var toggle = new Toggle
			{
				value = value
			};
			toggle.RegisterValueChangedCallback(evt => onChange(evt.newValue));
			container.Add(toggle);

			var lbl = new Label(label)
			{
				style =
				{
					marginLeft = 5
				}
			};
			container.Add(lbl);

			parent.Add(container);
		}

		public static void Refresh(List<string> newKeys) { }

		public void RefreshUI()
		{
			if (root is not { childCount: > 2 }) return;
			if (root[2] is { } arrayContainer)
				EditorApplication.delayCall += () => RefreshArrayUI(arrayContainer);
		}

		public bool ShouldHideKey(string key, string tabName)
		{
			if (HidePlayerPrefContains == null || HidePlayerPrefContains.Length == 0)
				return false;

			foreach (var item in HidePlayerPrefContains)
			{
				if (string.IsNullOrEmpty(item.containsString))
					continue;

				if (key.Contains(item.containsString))
				{
					var isException = false;
					if (item.exceptions != null)
					{
						if (item.exceptions.Any(exception => !string.IsNullOrEmpty(exception) && key == exception))
						{
							isException = true;
						}
					}

					if (isException)
						continue;

					switch (tabName.ToLower())
					{
						case "all":
							if (item.hideFromAll) return true;
							break;
						case "pin":
							if (item.hideFromPin) return true;
							break;
						case "live":
							if (item.hideFromLive) return true;
							break;
					}
				}
			}

			return false;
		}
	}
}