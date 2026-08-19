using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using PPM = Elinis.PlayerPrefsManager.Runtime.PlayerPrefsManager;

namespace Elinis.PlayerPrefsManager.Editors
{
	public static class PlayerPrefsExporter
	{
		[Serializable]
		private class PlayerPrefEntry
		{
			public string key;
			public string type;
			public string value;
		}

		[Serializable]
		private class PlayerPrefsExportWrapper
		{
			public List<PlayerPrefEntry> prefs;
		}

		/// <summary>
		/// Exports every resolvable pref (including AdvancedPlayerPrefs bool/color/vector/quaternion
		/// types) as JSON. Transform values are included for reference but flagged as not
		/// re-importable, since reconstructing an exact quaternion from the display string's Euler
		/// angles would be lossy.
		/// </summary>
		/// <param name="rawKeys">Raw storage keys, as reported by PlayerPrefsStorageAccessor.</param>
		public static void ExportAllPrefsAsJson(IEnumerable<string> rawKeys)
		{
			var exportList = new List<PlayerPrefEntry>();

			foreach (var k in rawKeys)
			{
				if (!PPM.TryResolveDisplayEntry(k, preferAdvanced: true, out var type, out var value))
					continue;

				exportList.Add(new PlayerPrefEntry { key = k, type = type, value = value });
			}

			var json = JsonUtility.ToJson(new PlayerPrefsExportWrapper { prefs = exportList }, true);
			var path = EditorUtility.SaveFilePanel("Export PlayerPrefs as JSON", Application.dataPath, "PlayerPrefsExport.json", "json");
			if (string.IsNullOrEmpty(path)) return;

			System.IO.File.WriteAllText(path, json);
			EditorUtility.RevealInFinder(path);

			var transformCount = exportList.Count(e => e.type == "transform");
			if (transformCount > 0)
				Debug.LogWarning($"[Elinis] Exported {transformCount} transform pref(s) for reference only - " +
								 "they won't be re-created on import (see PlayerPrefsImporter).");
		}
	}
}