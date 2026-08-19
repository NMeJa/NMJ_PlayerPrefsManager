using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Elinis.PlayerPrefsManager.Editors
{
	public class ImageManager
	{
		// Keep this ID unique
		private const string ID = "[ElinisPlayerPrefsManager] com.elinis.playerprefsmanager";

		private static string imageManagerPath;

		private static string GetAssetDir()
		{
			if (imageManagerPath != null) return imageManagerPath;
			foreach (var assetGuid in AssetDatabase.FindAssets("ImageManager"))
			{
				var assetPath = AssetDatabase.GUIDToAssetPath(assetGuid);
				var fileName = Path.GetFileName(assetPath);

				if (!fileName.Equals("ImageManager.cs")) continue;
				if (!File.ReadLines(Path.GetFullPath(assetPath)).Any(line => line.Contains(ID))) continue;
				imageManagerPath = Path.GetDirectoryName(assetPath) + Path.DirectorySeparatorChar;
				return imageManagerPath;
			}

			throw new Exception("Cannot find Elinis ImageManager.cs in the project.");
		}

		public static Texture2D GetOsIcon()
		{
#if UNITY_EDITOR_WIN
			return OsWinIcon;
#elif UNITY_EDITOR_OSX
            return OsMacIcon;
#elif UNITY_EDITOR_LINUX
            return OsLinuxIcon;
#endif
		}

		private static Texture2D osLinuxIcon;

		public static Texture2D OsLinuxIcon
		{
			get
			{
				if (!osLinuxIcon) osLinuxIcon = (Texture2D)AssetDatabase.LoadAssetAtPath(GetAssetDir() + "os_linux_icon.png", typeof(Texture2D));
				return osLinuxIcon;
			}
		}

		private static Texture2D osWinIcon;

		public static Texture2D OsWinIcon
		{
			get
			{
				if (!osWinIcon) osWinIcon = (Texture2D)AssetDatabase.LoadAssetAtPath(GetAssetDir() + "os_win_icon.png", typeof(Texture2D));
				return osWinIcon;
			}
		}

		private static Texture2D osMacIcon;

		public static Texture2D OsMacIcon
		{
			get
			{
				if (!osMacIcon) osMacIcon = (Texture2D)AssetDatabase.LoadAssetAtPath(GetAssetDir() + "os_mac_icon.png", typeof(Texture2D));
				return osMacIcon;
			}
		}

		private static GUIContent[] spinWheelIcons;

		public static GUIContent[] SpinWheelIcons
		{
			get
			{
				if (spinWheelIcons != null) return spinWheelIcons;
				spinWheelIcons = new GUIContent[12];
				for (var i = 0; i < 12; i++)
				{
					spinWheelIcons[i] = EditorGUIUtility.IconContent("WaitSpin" + i.ToString("00"));
				}

				return spinWheelIcons;
			}
		}

		private static Texture2D refresh;

		public static Texture2D Refresh
		{
			get
			{
				if (!refresh) refresh = (Texture2D)AssetDatabase.LoadAssetAtPath(GetAssetDir() + "refresh.png", typeof(Texture2D));
				return refresh;
			}
		}

		private static Texture2D trash;

		public static Texture2D Trash
		{
			get
			{
				if (!trash) trash = (Texture2D)AssetDatabase.LoadAssetAtPath(GetAssetDir() + "trash.png", typeof(Texture2D));
				return trash;
			}
		}

		private static Texture2D watching;

		public static Texture2D Watching
		{
			get
			{
				if (!watching) watching = (Texture2D)AssetDatabase.LoadAssetAtPath(GetAssetDir() + "watching.png", typeof(Texture2D));
				return watching;
			}
		}

		private static Texture2D notWatching;

		public static Texture2D NotWatching
		{
			get
			{
				if (!notWatching) notWatching = (Texture2D)AssetDatabase.LoadAssetAtPath(GetAssetDir() + "not_watching.png", typeof(Texture2D));
				return notWatching;
			}
		}

		private static Texture2D sortDisabled;

		public static Texture2D SortDisabled
		{
			get
			{
				if (!sortDisabled) sortDisabled = (Texture2D)AssetDatabase.LoadAssetAtPath(GetAssetDir() + "sort.png", typeof(Texture2D));
				return sortDisabled;
			}
		}

		private static Texture2D sortAscending;

		public static Texture2D SortAscending
		{
			get
			{
				if (!sortAscending) sortAscending = (Texture2D)AssetDatabase.LoadAssetAtPath(GetAssetDir() + "sort_asc.png", typeof(Texture2D));
				return sortAscending;
			}
		}

		private static Texture2D sortDescending;

		public static Texture2D SortDescending
		{
			get
			{
				if (!sortDescending) sortDescending = (Texture2D)AssetDatabase.LoadAssetAtPath(GetAssetDir() + "sort_desc.png", typeof(Texture2D));
				return sortDescending;
			}
		}
	}
}