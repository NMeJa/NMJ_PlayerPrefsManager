using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Elinis.PlayerPrefsManager.Editors
{
	[Serializable]
	public class PlayerPrefNotificationData
	{
		public string key;
		public string lastValue;
		public bool isTracked;
	}

	public static class PlayerPrefChangeNotifier
	{
		private static readonly Dictionary<string, PlayerPrefNotificationData> trackedPrefs = new();
		private static double lastCheckTime;
		private static bool isInitialized = false;
		private const double CheckInterval = 0.5;

		private const string TRACKED_KEYS_PREF = "Elinis.PlayerPrefChangeNotifier_TrackedKeys";

		public static void Initialize()
		{
			if (isInitialized) return;
			RestoreTrackedKeys();
			EditorApplication.update += CheckForChanges;
			isInitialized = true;
		}

		private static void RestoreTrackedKeys()
		{
			var savedKeys = EditorPrefs.GetString(TRACKED_KEYS_PREF, "");
			if (string.IsNullOrEmpty(savedKeys)) return;
			var keyArray = savedKeys.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
			foreach (var key in keyArray)
			{
				if (!string.IsNullOrEmpty(key) && !trackedPrefs.ContainsKey(key))
				{
					trackedPrefs[key] = new PlayerPrefNotificationData
					{
						key = key,
						isTracked = true,
						lastValue = GetPlayerPrefValue(key)
					};
				}
			}
		}

		private static void SaveTrackedKeys()
		{
			var trackedKeysList = (from kvp in trackedPrefs where kvp.Value.isTracked select kvp.Key).ToList();

			EditorPrefs.SetString(TRACKED_KEYS_PREF, string.Join("|", trackedKeysList));
		}

		public static void Cleanup()
		{
			if (!isInitialized) return;
			EditorApplication.update -= CheckForChanges;
			SaveTrackedKeys();
			isInitialized = false;
		}

		public static void TrackPlayerPref(string key)
		{
			if (!trackedPrefs.ContainsKey(key))
				trackedPrefs[key] = new PlayerPrefNotificationData();

			trackedPrefs[key].key = key;
			trackedPrefs[key].isTracked = true;
			trackedPrefs[key].lastValue = GetPlayerPrefValue(key);
			SaveTrackedKeys();
		}

		public static void UntrackPlayerPref(string key)
		{
			if (trackedPrefs.TryGetValue(key, out var pref))
				pref.isTracked = false;
			SaveTrackedKeys();
		}

		public static bool IsTracked(string key)
		{
			return trackedPrefs.ContainsKey(key) && trackedPrefs[key].isTracked;
		}

		public static List<string> GetTrackedKeys()
		{
			return (from kvp in trackedPrefs where kvp.Value.isTracked select kvp.Key).ToList();
		}

		private static void CheckForChanges()
		{
			if (EditorApplication.timeSinceStartup - lastCheckTime < CheckInterval)
				return;

			lastCheckTime = EditorApplication.timeSinceStartup;

			var keysToRemove = new List<string>();

			foreach (var kvp in trackedPrefs)
			{
				if (!kvp.Value.isTracked) continue;

				var currentValue = GetPlayerPrefValue(kvp.Key);

				if (!PlayerPrefs.HasKey(kvp.Key))
				{
					if (!string.IsNullOrEmpty(kvp.Value.lastValue))
					{
						ShowNotification(kvp.Key, "DELETED", kvp.Value.lastValue);
						keysToRemove.Add(kvp.Key);
					}

					continue;
				}

				if (kvp.Value.lastValue == currentValue) continue;
				ShowNotification(kvp.Key, currentValue, kvp.Value.lastValue);
				kvp.Value.lastValue = currentValue;
			}

			foreach (var key in keysToRemove)
				trackedPrefs.Remove(key);
		}

		private static string GetPlayerPrefValue(string key)
		{
			if (!PlayerPrefs.HasKey(key))
				return string.Empty;

			try
			{
				var intVal = PlayerPrefs.GetInt(key, int.MinValue);
				if (intVal != int.MinValue)
					return intVal.ToString();

				var floatVal = PlayerPrefs.GetFloat(key, float.MinValue);
				return Math.Abs(floatVal - float.MinValue) > 0.0001f ? floatVal.ToString("F6") : PlayerPrefs.GetString(key, "");
			}
			catch
			{
				return PlayerPrefs.GetString(key, string.Empty);
			}
		}

		private static void ShowNotification(string key, string newValue, string oldValue = "")
		{
			var notificationWindow = ScriptableObject.CreateInstance<PlayerPrefNotificationWindow>();
			notificationWindow.titleContent = new GUIContent("PlayerPref Changed");

			var size = new Vector2(300, 80);
			var position = new Vector2(Screen.currentResolution.width - size.x - 20, 20);

			notificationWindow.position = new Rect(position, size);
			notificationWindow.SetNotificationData(key, newValue, oldValue);
			notificationWindow.ShowPopup();

			EditorApplication.delayCall += () =>
				{
					const float delayTime = 3.0f;
					var startTime = EditorApplication.timeSinceStartup;

					EditorApplication.CallbackFunction checkClose = null;
					checkClose = () =>
						{
							if (!(EditorApplication.timeSinceStartup - startTime >= delayTime)) return;
							if (notificationWindow)
								notificationWindow.Close();
							EditorApplication.update -= checkClose;
						};
					EditorApplication.update += checkClose;
				};
		}

		public static void ClearAllTracking()
		{
			trackedPrefs.Clear();
		}
	}
}