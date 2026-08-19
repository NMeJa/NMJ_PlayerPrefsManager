using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elinis.PlayerPrefsManager.Editors
{
	public class CategoryTabView
	{
		private Action onRefresh;
		private readonly Toolbar subTabsToolbar;
		private readonly ListView categoryListView;

		private List<string> availableCategories = new();
		private Dictionary<string, string> prefCategories = new();
		private List<(string key, string type, string value)> allItems = new();

		private string activeCategory = "UnCategorized";

		public CategoryTabView(VisualElement parent, Action onRefresh)
		{
			this.onRefresh = onRefresh;

			subTabsToolbar = new Toolbar
			{
				style =
				{
					flexWrap = Wrap.Wrap,
					minHeight = 24,
					backgroundColor = new Color(0.2f, 0.2f, 0.2f, 1f)
				}
			};
			parent.Add(subTabsToolbar);

			categoryListView = new ListView
			{
				style =
				{
					flexGrow = 1,
					minHeight = 0
				},
				fixedItemHeight = EPMStyles.RowHeight
			};
			parent.Add(categoryListView);
		}

		public void Refresh(List<string> updatedCategories, Dictionary<string, string> updatedPrefCategories, List<(string key, string type, string value)> updatedItems)
		{
			availableCategories = updatedCategories ?? new List<string> { "UnCategorized" };
			prefCategories = updatedPrefCategories ?? new Dictionary<string, string>();
			allItems = updatedItems ?? new List<(string, string, string)>();

			if (!availableCategories.Contains(activeCategory))
				activeCategory = availableCategories.FirstOrDefault() ?? "UnCategorized";

			RebuildSubTabs();
			RebuildListView();
		}

		private void RebuildSubTabs()
		{
			subTabsToolbar.Clear();

			foreach (var category in availableCategories)
			{
				var btn = new Button(() =>
					{
						activeCategory = category;
						RebuildSubTabs();
						RebuildListView();
					})
				{
					text = category
				};

				if (category == activeCategory)
				{
					btn.style.backgroundColor = EPMStyles.TabActiveBackground;
					btn.style.borderBottomColor = EPMStyles.TabActiveBorder;
					btn.style.borderBottomWidth = 2;
				}
				else
				{
					btn.style.backgroundColor = EPMStyles.TabInactiveBackground;
					btn.style.borderBottomWidth = 0;
				}

				subTabsToolbar.Add(btn);
			}
		}

		private void RebuildListView()
		{
			var filteredItems = (allItems.Select(item => new { item, itemCat = prefCategories.GetValueOrDefault(item.key, "UnCategorized") })
										 .Where(@t => @t.itemCat == activeCategory)
										 .Select(@t => @t.item)).ToList();

			categoryListView.itemsSource = filteredItems;

			categoryListView.makeItem = () =>
				{
					var row = new VisualElement
					{
						style =
						{
							flexDirection = FlexDirection.Row,
							alignItems = Align.Center,
							height = EPMStyles.RowHeight,
							paddingLeft = 8,
							paddingRight = 8,
							borderBottomWidth = 1,
							borderBottomColor = EPMStyles.RowBorder
						}
					};

					var keyLabel = new Label
					{
						style =
						{
							minWidth = 200,
							flexGrow = 1,
							unityTextAlign = TextAnchor.MiddleLeft,
							fontSize = 12,
							unityFontStyleAndWeight = FontStyle.Bold
						}
					};
					row.Add(keyLabel);

					var typeLabel = new Label
					{
						style =
						{
							minWidth = 60,
							marginLeft = 8,
							unityTextAlign = TextAnchor.MiddleCenter,
							fontSize = 11,
							backgroundColor = EPMStyles.BadgeBackground,
							paddingLeft = 6,
							paddingRight = 6,
							paddingTop = 2,
							paddingBottom = 2,
							borderTopLeftRadius = 3,
							borderTopRightRadius = 3,
							borderBottomLeftRadius = 3,
							borderBottomRightRadius = 3
						}
					};
					row.Add(typeLabel);

					var valueLabel = new Label
					{
						style =
						{
							minWidth = 150,
							marginLeft = 8,
							unityTextAlign = TextAnchor.MiddleLeft,
							fontSize = 11,
							color = EPMStyles.ValueText
						}
					};
					row.Add(valueLabel);

					return row;
				};

			categoryListView.bindItem = (element, index) =>
				{
					if (index < 0 || index >= filteredItems.Count) return;
					// ReSharper disable once InlineTemporaryVariable
					var row = element;
					var keyLabel = row.ElementAt(0) as Label;
					var typeLabel = row.ElementAt(1) as Label;
					var valueLabel = row.ElementAt(2) as Label;

					var entry = filteredItems[index];

					// Zebra striping
					row.style.backgroundColor = EPMStyles.GetZebraColor(index);

					if (keyLabel != null) keyLabel.text = entry.key;
					if (typeLabel == null) return;
					typeLabel.text = entry.type;
					if (valueLabel != null) valueLabel.text = entry.value;

					typeLabel.style.color = EPMStyles.GetTypeColor(entry.type);
				};

			categoryListView.Rebuild();
			categoryListView.schedule.Execute(() => categoryListView.Rebuild()).ExecuteLater(0);
		}
	}
}