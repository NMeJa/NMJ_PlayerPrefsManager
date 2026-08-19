using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elinis.PlayerPrefsManager.Editors
{
	public class LiveTabView
	{
		private readonly ListView liveListView;
		private readonly Action onRefresh;
		public List<(string key, string type, string value, string lastUpdated)> items = new List<(string, string, string, string)>();

		public LiveTabView(VisualElement parent, Action onRefresh)
		{
			this.onRefresh = onRefresh;
			liveListView = new ListView();
			liveListView.style.minHeight = 0;
			parent.Add(liveListView);
		}

		public void Refresh(List<(string key, string type, string value, string lastUpdated)> newItems)
		{
			items = newItems;
			liveListView.itemsSource = items;
			liveListView.fixedItemHeight = EPMStyles.RowHeight;
			liveListView.makeItem = () =>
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

					var timeLabel = new Label
					{
						style =
						{
							minWidth = 150,
							marginLeft = 8,
							unityTextAlign = TextAnchor.MiddleLeft,
							fontSize = 11,
							color = EPMStyles.SubtleText
						}
					};
					row.Add(timeLabel);

					return row;
				};

			liveListView.bindItem = (item, index) =>
				{
					if (index < 0 || index >= items.Count) return;
					// ReSharper disable once InlineTemporaryVariable
					var row = item;
					var keyLabel = row.ElementAt(0) as Label;
					var typeLabel = row.ElementAt(1) as Label;
					var valueLabel = row.ElementAt(2) as Label;
					var timeLabel = row.ElementAt(3) as Label;

					var entry = items[index];

					// Zebra striping
					row.style.backgroundColor = EPMStyles.GetZebraColor(index);

					if (keyLabel != null) keyLabel.text = entry.key;
					if (typeLabel == null) return;
					typeLabel.text = entry.type;
					if (valueLabel != null) valueLabel.text = entry.value;
					if (timeLabel != null) timeLabel.text = entry.lastUpdated;

					typeLabel.style.color = EPMStyles.GetTypeColor(entry.type);
				};

			liveListView.Rebuild();
			liveListView.schedule.Execute(() => liveListView.Rebuild()).ExecuteLater(0);
			onRefresh?.Invoke();
		}
	}
}