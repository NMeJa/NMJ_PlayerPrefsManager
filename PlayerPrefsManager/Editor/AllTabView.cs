using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using PPM = Elinis.PlayerPrefsManager.Runtime.PlayerPrefsManager;

namespace Elinis.PlayerPrefsManager.Editors
{
	// NOTE: Not currently instantiated by the PlayerPrefsManagerWindow (which builds its own inline
	// list + category dropdown for All tab). Kept and fixed as a lighter-weight, reusable
	// key/type/value list in case you want to swap it in as an alternative "All" tab layout.
	public class AllTabView
	{
		private VisualElement root;
		private ListView listView;
		private Action<string> onSelectKey;
		private Action onRefresh;
		public List<string> playerPrefKeys = new();

		public AllTabView(VisualElement parent, Action<string> onSelectKey, Action onRefresh)
		{
			root = parent;
			this.onSelectKey = onSelectKey;
			this.onRefresh = onRefresh;
			listView = new ListView();
			listView.style.flexGrow = 1;
			listView.style.minHeight = 0;
			listView.style.height = StyleKeyword.Auto;
			root.Add(listView);
			listView.selectionType = SelectionType.Single;
			listView.selectionChanged += (selectedItems) =>
				{
					if (listView.selectedIndex >= 0 && listView.selectedIndex < playerPrefKeys.Count)
						onSelectKey?.Invoke(playerPrefKeys[listView.selectedIndex]);
				};
		}

		public void Refresh(List<string> keys, bool showAdvanced)
		{
			playerPrefKeys = keys;
			listView.itemsSource = playerPrefKeys;
			listView.fixedItemHeight = EPMStyles.RowHeight;
			listView.makeItem = () =>
				{
					var row = new VisualElement();
					row.style.flexDirection = FlexDirection.Row;
					row.style.alignItems = Align.Center;
					row.style.height = EPMStyles.RowHeight;
					row.style.paddingLeft = 8;
					row.style.paddingRight = 8;
					row.style.borderBottomWidth = 1;
					row.style.borderBottomColor = EPMStyles.RowBorder;

					// Key name
					var keyLabel = new Label();
					keyLabel.style.minWidth = 200;
					keyLabel.style.flexGrow = 1;
					keyLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
					keyLabel.style.fontSize = 12;
					keyLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
					row.Add(keyLabel);

					// Type badge
					var typeLabel = new Label();
					typeLabel.style.minWidth = 70;
					typeLabel.style.marginLeft = 8;
					typeLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
					typeLabel.style.fontSize = 11;
					typeLabel.style.backgroundColor = EPMStyles.BadgeBackground;
					typeLabel.style.paddingLeft = 6;
					typeLabel.style.paddingRight = 6;
					typeLabel.style.paddingTop = 2;
					typeLabel.style.paddingBottom = 2;
					typeLabel.style.borderTopLeftRadius = 3;
					typeLabel.style.borderTopRightRadius = 3;
					typeLabel.style.borderBottomLeftRadius = 3;
					typeLabel.style.borderBottomRightRadius = 3;
					row.Add(typeLabel);

					// Value
					var valueLabel = new Label();
					valueLabel.style.minWidth = 150;
					valueLabel.style.marginLeft = 8;
					valueLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
					valueLabel.style.fontSize = 11;
					valueLabel.style.color = EPMStyles.ValueText;
					row.Add(valueLabel);

					return row;
				};

			listView.bindItem = (item, index) =>
				{
					var row = item as VisualElement;
					var keyLabel = row.ElementAt(0) as Label;
					var typeLabel = row.ElementAt(1) as Label;
					var valueLabel = row.ElementAt(2) as Label;

					var key = playerPrefKeys[index];

					// Zebra striping
					row.style.backgroundColor = EPMStyles.GetZebraColor(index);

					keyLabel.text = key;

					if (!PPM.TryResolveDisplayEntry(key, showAdvanced, out var type, out var value))
					{
						type = "unknown";
						value = "N/A";
					}

					typeLabel.text = type;
					typeLabel.style.color = EPMStyles.GetTypeColor(type);

					valueLabel.text = value.Length > 50 ? value.Substring(0, 47) + "..." : value;
				};

			listView.Rebuild();

			// UI Toolkit's ListView can mis-measure its last row right after becoming visible
			// again (e.g. switching back to this tab) because layout hasn't settled yet. A
			// one-tick deferred rebuild fixes the intermittent clipped/cut-off last row.
			listView.schedule.Execute(() => listView.Rebuild()).ExecuteLater(0);

			onRefresh?.Invoke();
		}
	}
}