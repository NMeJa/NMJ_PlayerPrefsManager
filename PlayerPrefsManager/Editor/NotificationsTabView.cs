using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elinis.PlayerPrefsManager.Editors
{
	public class NotificationsTabView
	{
		private readonly ListView notificationsListView;
		private readonly Action onRefresh;
		public List<(string key, string type, string value, bool isTracked)> items = new();
		public Action<string, bool> OnNotificationToggle;

		public NotificationsTabView(VisualElement parent, Action onRefresh)
		{
			this.onRefresh = onRefresh;

			var headerContainer = new VisualElement
			{
				style =
				{
					flexDirection = FlexDirection.Row,
					alignItems = Align.Center,
					paddingLeft = 12,
					paddingRight = 12,
					paddingTop = 8,
					paddingBottom = 8,
					backgroundColor = new Color(0.2f, 0.2f, 0.2f, 1f),
					borderBottomWidth = 1,
					borderBottomColor = new Color(0.4f, 0.4f, 0.4f, 1f)
				}
			};
			parent.Add(headerContainer);

			var headerTitle = new Label("PlayerPrefs Notifications")
			{
				style =
				{
					fontSize = 14,
					unityFontStyleAndWeight = FontStyle.Bold,
					marginRight = 16
				}
			};
			headerContainer.Add(headerTitle);

			var headerDescription = new Label("Enable notifications for PlayerPrefs you want to monitor for changes")
			{
				style =
				{
					fontSize = 11,
					color = EPMStyles.SubtleText
				}
			};
			headerContainer.Add(headerDescription);

			notificationsListView = new ListView
			{
				fixedItemHeight = EPMStyles.RowHeight,
				style =
				{
					flexGrow = 1,
					minHeight = 0
				}
			};
			parent.Add(notificationsListView);
		}

		public void Refresh(List<(string key, string type, string value, bool isTracked)> newItems)
		{
			items = newItems;
			notificationsListView.itemsSource = items;

			notificationsListView.makeItem = () =>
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

					var checkbox = new Toggle
					{
						style =
						{
							marginRight = 12,
							flexShrink = 0,
							width = 20,
							height = 20,
							minWidth = 20,
							minHeight = 20
						},
						tooltip = "Enable notifications for this PlayerPref"
					};
					row.Add(checkbox);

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

					var statusLabel = new Label
					{
						style =
						{
							minWidth = 80,
							marginLeft = 8,
							unityTextAlign = TextAnchor.MiddleCenter,
							fontSize = 10,
							paddingLeft = 4,
							paddingRight = 4,
							paddingTop = 1,
							paddingBottom = 1,
							borderTopLeftRadius = 2,
							borderTopRightRadius = 2,
							borderBottomLeftRadius = 2,
							borderBottomRightRadius = 2
						}
					};
					row.Add(statusLabel);

					return row;
				};

			notificationsListView.bindItem = (item, index) =>
				{
					// ReSharper disable once InlineTemporaryVariable
					var row = item;
					var checkbox = row.ElementAt(0) as Toggle;
					var keyLabel = row.ElementAt(1) as Label;
					var typeLabel = row.ElementAt(2) as Label;
					var valueLabel = row.ElementAt(3) as Label;
					var statusLabel = row.ElementAt(4) as Label;

					var entry = items[index];

					// Zebra striping
					row.style.backgroundColor = EPMStyles.GetZebraColor(index);

					if (keyLabel != null) keyLabel.text = entry.key;
					if (typeLabel != null)
					{
						typeLabel.text = entry.type;
						if (valueLabel != null) valueLabel.text = entry.value;

						checkbox?.SetValueWithoutNotify(entry.isTracked);

						if (entry.isTracked)
						{
							if (statusLabel != null)
							{
								statusLabel.text = "TRACKING";
								statusLabel.style.backgroundColor = EPMStyles.TrackingActiveBackground;
								statusLabel.style.color = Color.white;
							}
						}
						else
						{
							if (statusLabel != null)
							{
								statusLabel.text = "INACTIVE";
								statusLabel.style.backgroundColor = EPMStyles.TrackingInactiveBackground;
								statusLabel.style.color = EPMStyles.SubtleText;
							}
						}

						typeLabel.style.color = EPMStyles.GetTypeColor(entry.type);
					}

					if (checkbox.userData is EventCallback<ChangeEvent<bool>> previousToggleCallback)
						checkbox.UnregisterValueChangedCallback(previousToggleCallback);

					EventCallback<ChangeEvent<bool>> toggleCallback = evt => OnNotificationToggle?.Invoke(entry.key, evt.newValue);
					checkbox.userData = toggleCallback;
					checkbox.RegisterValueChangedCallback(toggleCallback);
				};

			notificationsListView.Rebuild();
			notificationsListView.schedule.Execute(() => notificationsListView.Rebuild()).ExecuteLater(0);
			onRefresh?.Invoke();
		}
	}
}