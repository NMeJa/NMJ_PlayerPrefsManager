using UnityEngine;

namespace Elinis.PlayerPrefsManager.Editors
{
	/// <summary>
	/// Small platform-agnostic helpers shared by the editor window and the exporter/importer.
	///
	/// Actual key discovery (reading the Windows registry / macOS plist / Linux prefs xml) now
	/// lives entirely in PlayerPrefsStorageAccessor, which is cross-platform. This class
	/// previously duplicated a Windows-only registry reader (GetUserKeyToRegistryKeyMap) that
	/// silently returned an empty result on macOS/Linux - every tab in the window relied on that
	/// method, which meant the whole tool showed zero PlayerPrefs on non-Windows editors even
	/// though the file-watching/registry infrastructure for Mac and Linux already existed and
	/// just wasn't wired up. That method has been removed in favor of PlayerPrefsStorageAccessor.
	/// </summary>
	public static class PlayerPrefsKeyUtility
	{
		/// <summary>
		/// Returns true if a key is a Unity internal / default system key (e.g. unity.*, screenmanager resolution, etc.)
		/// </summary>
		public static bool IsSystemKey(string key)
		{
			if (string.IsNullOrEmpty(key)) return false;
			var lower = key.ToLower();
			return lower.StartsWith("unity.") ||
				   lower.StartsWith("unity_") ||
				   lower == "unitygraphicsquality" ||
				   lower.StartsWith("screenmanager") ||
				   lower.StartsWith("unityselectmonitor") ||
				   lower.StartsWith("com.unity.");
		}

		/// <summary>
		/// Returns a human-readable description of where PlayerPrefs are physically stored on the
		/// current platform, for display only (the actual accessor builds its own path).
		/// </summary>
		public static string GetStoragePath()
		{
#if UNITY_EDITOR_WIN
			return @"<CurrentUser>\SOFTWARE\Unity\UnityEditor\" + Application.companyName + @"\" + Application.productName;
#elif UNITY_EDITOR_OSX
			return "~/Library/Preferences/unity." + Application.companyName + "." + Application.productName + ".plist";
#elif UNITY_EDITOR_LINUX
			return "~/.config/unity3d/" + Application.companyName + "/" + Application.productName + "/prefs";
#else
			return "Unknown platform";
#endif
		}
	}
}