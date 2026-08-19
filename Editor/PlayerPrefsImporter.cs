using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace NMJ.Prefs.Editor
{
	public static class PlayerPrefsImporter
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

		public static void ImportAllPrefsFromJson()
		{
			var path = EditorUtility.OpenFilePanel("Import PlayerPrefs from JSON", Application.dataPath, "json");
			if (string.IsNullOrEmpty(path))
			{
				Debug.LogWarning("[NMJ] No file selected for import.");
				return;
			}

			var json = System.IO.File.ReadAllText(path);
			PlayerPrefsExportWrapper wrapper;
			try
			{
				wrapper = JsonUtility.FromJson<PlayerPrefsExportWrapper>(json);
			}
			catch (Exception ex)
			{
				Debug.LogError("[NMJ] Failed to parse JSON: " + ex.Message);
				return;
			}

			if (wrapper?.prefs == null)
			{
				Debug.LogError("[NMJ] JSON file is not in the correct format (missing 'prefs' array).");
				return;
			}

			var imported = 0;
			var skipped = 0;

			foreach (var entry in wrapper.prefs)
			{
				if (entry == null || string.IsNullOrEmpty(entry.key) || string.IsNullOrEmpty(entry.type))
				{
					skipped++;
					continue;
				}

				try
				{
					if (ImportEntry(entry.key, entry.type, entry.value))
						imported++;
					else
					{
						skipped++;
						Debug.LogWarning($"[NMJ] Could not import key '{entry.key}' ({entry.type}): '{entry.value}'");
					}
				}
				catch (Exception ex)
				{
					skipped++;
					Debug.LogError($"[NMJ] Error importing key '{entry.key}': {ex.Message}");
				}
			}

			PlayerPrefs.Save();
			EditorUtility.DisplayDialog("Import Complete",
										$"Imported {imported} PlayerPrefs from JSON." +
										(skipped > 0 ? $"\n{skipped} entries were skipped (see Console for details)." : ""),
										"OK");
		}

		private static bool ImportEntry(string key, string type, string value)
		{
			switch (type)
			{
				case "int":
					if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)) return false;
					PlayerPrefsManager.SetInt(key, i);
					return true;

				case "float":
					if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var f)) return false;
					PlayerPrefsManager.SetFloat(key, f);
					return true;

				case "string":
					PlayerPrefsManager.SetString(key, value ?? string.Empty);
					return true;

				case "bool":
					if (!bool.TryParse(value, out var b)) return false;
					PlayerPrefsManager.SetBool(key, b);
					return true;

				case "color":
				{
					if (!TryParseRgba(value, out var color)) return false;
					PlayerPrefsManager.SetColor(key, color);
					return true;
				}

				case "vector2":
				{
					var p = ParseFloatList(value);
					if (p == null || p.Length != 2) return false;
					PlayerPrefsManager.SetVector2(key, new Vector2(p[0], p[1]));
					return true;
				}

				case "vector3":
				{
					var p = ParseFloatList(value);
					if (p == null || p.Length != 3) return false;
					PlayerPrefsManager.SetVector3(key, new Vector3(p[0], p[1], p[2]));
					return true;
				}

				case "vector4":
				{
					var p = ParseFloatList(value);
					if (p == null || p.Length != 4) return false;
					PlayerPrefsManager.SetVector4(key, new Vector4(p[0], p[1], p[2], p[3]));
					return true;
				}

				case "quaternion":
				{
					var p = ParseFloatList(value);
					if (p == null || p.Length != 4) return false;
					PlayerPrefsManager.SetQuaternion(key, new Quaternion(p[0], p[1], p[2], p[3]));
					return true;
				}

				default:
					// "transform" is exported for reference only - GetAdvancedValueString reports
					// rotation as Euler angles, which can't be turned back into an exact quaternion.
					// "unknown" entries aren't re-importable either.
					return false;
			}
		}

		private static bool TryParseRgba(string value, out Color color)
		{
			color = default;
			if (string.IsNullOrEmpty(value)) return false;

			var trimmed = value.Trim();
			if (trimmed.StartsWith("RGBA(", StringComparison.OrdinalIgnoreCase))
				trimmed = trimmed[5..];
			trimmed = trimmed.TrimEnd(')');

			var parts = ParseFloatList(trimmed);
			if (parts == null || parts.Length != 4) return false;

			color = new Color(parts[0], parts[1], parts[2], parts[3]);
			return true;
		}

		private static float[] ParseFloatList(string value)
		{
			if (string.IsNullOrEmpty(value)) return null;

			var trimmed = value.Trim().Trim('(', ')');
			var pieces = trimmed.Split(',');
			var result = new float[pieces.Length];

			for (var i = 0; i < pieces.Length; i++)
			{
				if (!float.TryParse(pieces[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out result[i]))
					return null;
			}

			return result;
		}
	}
}