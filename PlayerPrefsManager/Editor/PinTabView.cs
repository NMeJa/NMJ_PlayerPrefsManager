using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elinis.PlayerPrefsManager.Editors
{
	public class PinTabView
	{
		private readonly ListView pinListView;
		private readonly Action onRefresh;
		public List<(string key, string type, string value, bool pinned, int updateCount)> items = new();
		public Action<string, bool> OnPinToggle;
		private Dictionary<string, List<(string value, string timestamp)>> changeHistory = new();

		public void SetChangeHistory(Dictionary<string, List<(string value, string timestamp)>> history)
		{
			changeHistory = history;
		}

		public PinTabView(VisualElement parent, Action onRefresh)
		{
			this.onRefresh = onRefresh;
			pinListView = new ListView();
			pinListView.style.minHeight = 0;
			parent.Add(pinListView);
		}

		public void Refresh(List<(string key, string type, string value, bool pinned, int updateCount)> newItems)
		{
			items = newItems;
			pinListView.itemsSource = items;
			pinListView.fixedItemHeight = EPMStyles.RowHeight;
			pinListView.makeItem = () =>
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

					var pinBtn = new Button
					{
						style =
						{
							width = 24,
							height = 20,
							marginRight = 8,
							fontSize = 12,
							flexShrink = 0
						}
					};
					row.Add(pinBtn);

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

					var updateCountLabel = new Label
					{
						style =
						{
							minWidth = 80,
							marginLeft = 8,
							unityTextAlign = TextAnchor.MiddleCenter,
							fontSize = 11,
							backgroundColor = EPMStyles.UpdateCountBackground,
							paddingLeft = 6,
							paddingRight = 6,
							paddingTop = 2,
							paddingBottom = 2,
							borderTopLeftRadius = 3,
							borderTopRightRadius = 3,
							borderBottomLeftRadius = 3,
							borderBottomRightRadius = 3,
							color = EPMStyles.UpdateCountText
						}
					};
					row.Add(updateCountLabel);

					return row;
				};

			pinListView.bindItem = (item, index) =>
				{
					// ReSharper disable once InlineTemporaryVariable
					var row = item;
					var pinBtn = row.ElementAt(0) as Button;
					var keyLabel = row.ElementAt(1) as Label;
					var typeLabel = row.ElementAt(2) as Label;
					var valueLabel = row.ElementAt(3) as Label;
					var updateCountLabel = row.ElementAt(4) as Label;

					var entry = items[index];

					// Zebra striping
					row.style.backgroundColor = EPMStyles.GetZebraColor(index);

					if (keyLabel != null) keyLabel.text = entry.key;
					if (typeLabel != null)
					{
						typeLabel.text = entry.type;
						if (valueLabel != null) valueLabel.text = entry.value;
						if (pinBtn != null) pinBtn.text = entry.pinned ? "★" : "☆";
						if (updateCountLabel != null)
						{
							updateCountLabel.text = $"Updates: {entry.updateCount}";

							// Build tooltip with change history
							if (changeHistory.ContainsKey(entry.key) && changeHistory[entry.key].Count > 0)
							{
								var history = changeHistory[entry.key];
								var tooltipText = $"Change History for '{entry.key}' (Last {history.Count} changes):\n\n";
								for (var i = history.Count - 1; i >= 0; i--)
								{
									var change = history[i];
									tooltipText += $"[{change.timestamp}] → {change.value}\n";
								}

								updateCountLabel.tooltip = tooltipText;
							}
							else
							{
								updateCountLabel.tooltip = "No changes recorded yet.\nChanges will appear here when the value updates.";
							}
						}

						typeLabel.style.color = EPMStyles.GetTypeColor(entry.type);
					}

					if (pinBtn == null) return;
					if (pinBtn.userData is Action previousClickHandler)
						pinBtn.clicked -= previousClickHandler;

					Action clickHandler = () => OnPinToggle?.Invoke(entry.key, entry.pinned);
					pinBtn.userData = clickHandler;
					pinBtn.clicked += clickHandler;
				};

			pinListView.Rebuild();

			// One-tick deferred rebuild fixes intermittent last-row clipping after this tab
			// becomes visible again (UI Toolkit can mis-measure right after display:none -> flex).
			pinListView.schedule.Execute(() => pinListView.Rebuild()).ExecuteLater(0);

			onRefresh?.Invoke();
		}
	}
}