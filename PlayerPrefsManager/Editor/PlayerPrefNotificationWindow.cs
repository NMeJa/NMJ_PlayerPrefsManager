using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elinis.PlayerPrefsManager.Editors
{
	/// <summary>
	/// Custom notification window that slides from the top-right corner.
	/// </summary>
	public class PlayerPrefNotificationWindow : EditorWindow
	{
		private string playerPrefKey;
		private string newValue;
		private string oldValue;
		private float animationStartTime;
		private Vector2 originalPosition;
		private Vector2 targetPosition;
		private bool isAnimating = true;

		private const float ANIMATION_DURATION = 0.3f;
		private const float SLIDE_DISTANCE = 320f;

		public void SetNotificationData(string key, string newVal, string oldVal = "")
		{
			playerPrefKey = key;
			newValue = newVal;
			oldValue = oldVal;

			targetPosition = position.position;
			originalPosition = new Vector2(targetPosition.x + SLIDE_DISTANCE, targetPosition.y);

			var rect = position;
			rect.position = originalPosition;
			position = rect;

			animationStartTime = (float)EditorApplication.timeSinceStartup;
			UpdateNotificationUI();
		}

		private void OnEnable()
		{
			CreateGUI();
			EditorApplication.update += UpdateAnimation;
		}

		private void OnDisable()
		{
			EditorApplication.update -= UpdateAnimation;
		}

		public void CreateGUI()
		{
			var root = rootVisualElement;
			root.style.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.95f);
			root.style.borderTopColor = EPMStyles.TabActiveBorder;
			root.style.borderTopWidth = 3;
			root.style.borderLeftWidth = 1;
			root.style.borderRightWidth = 1;
			root.style.borderBottomWidth = 1;
			root.style.borderLeftColor = new Color(0.5f, 0.5f, 0.5f, 1f);
			root.style.borderRightColor = new Color(0.5f, 0.5f, 0.5f, 1f);
			root.style.borderBottomColor = new Color(0.5f, 0.5f, 0.5f, 1f);
			root.style.paddingTop = 8;
			root.style.paddingBottom = 8;
			root.style.paddingLeft = 12;
			root.style.paddingRight = 12;

			var titleLabel = new Label("PlayerPref Changed")
			{
				name = "title",
				style =
				{
					fontSize = 12,
					color = EPMStyles.ValueText,
					unityFontStyleAndWeight = FontStyle.Bold,
					marginBottom = 4
				}
			};
			root.Add(titleLabel);

			var keyLabel = new Label("Key: ")
			{
				name = "keyLabel",
				style =
				{
					fontSize = 11,
					color = new Color(0.8f, 0.9f, 1f, 1f),
					marginBottom = 2
				}
			};
			root.Add(keyLabel);

			var valueLabel = new Label("Value: ")
			{
				name = "valueLabel",
				style =
				{
					fontSize = 10,
					color = new Color(0.7f, 0.8f, 0.7f, 1f),
					whiteSpace = WhiteSpace.Normal
				}
			};
			root.Add(valueLabel);

			var closeButton = new Button(Close)
			{
				text = "×",
				style =
				{
					position = Position.Absolute,
					top = 2,
					right = 2,
					width = 16,
					height = 16,
					fontSize = 12,
					backgroundColor = Color.clear,
					borderTopWidth = 0,
					borderBottomWidth = 0,
					borderLeftWidth = 0,
					borderRightWidth = 0,
					color = new Color(0.8f, 0.8f, 0.8f, 0.7f)
				}
			};
			root.Add(closeButton);
		}

		private void UpdateNotificationUI()
		{
			var root = rootVisualElement;
			var keyLabel = root.Q<Label>("keyLabel");
			var valueLabel = root.Q<Label>("valueLabel");

			if (keyLabel == null || valueLabel == null) return;
			keyLabel.text = $"Key: {playerPrefKey}";

			string valueText;
			if (newValue == "DELETED")
			{
				valueText = $"DELETED (was: {oldValue})";
				keyLabel.style.color = new Color(1f, 0.6f, 0.6f, 1f);
			}
			else if (string.IsNullOrEmpty(oldValue))
			{
				valueText = $"New value: {newValue}";
			}
			else
			{
				valueText = $"Changed to: {newValue}";
			}

			valueLabel.text = valueText;
		}

		private void UpdateAnimation()
		{
			if (!isAnimating) return;

			var elapsed = (float)EditorApplication.timeSinceStartup - animationStartTime;
			var progress = Mathf.Clamp01(elapsed / ANIMATION_DURATION);
			var easedProgress = 1f - (1f - progress) * (1f - progress);

			var currentPos = Vector2.Lerp(originalPosition, targetPosition, easedProgress);

			var rect = position;
			rect.position = currentPos;
			position = rect;

			if (progress >= 1f)
				isAnimating = false;

			Repaint();
		}
	}
}