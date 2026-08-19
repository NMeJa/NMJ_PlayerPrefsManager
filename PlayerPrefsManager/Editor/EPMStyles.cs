using UnityEngine;

namespace Elinis.PlayerPrefsManager.Editors
{
	/// <summary>
	/// Shared style constants and utilities for the PlayerPrefs Editor window.
	/// </summary>
	public static class EPMStyles
	{
		/// <summary>
		/// The single source of truth for list row height. Used both as each ListView's
		/// fixedItemHeight AND as each row's explicit style.height, so the two can never drift
		/// out of sync (a mismatch there was the cause of the last-row-gets-clipped bug: rows
		/// were rendering taller than the height the ListView had budgeted for them).
		/// </summary>
		public const float RowHeight = 32f;

		// Zebra striping colors
		public static readonly Color ZebraLight = new(0.0f, 0.0f, 0.0f, 0.0f);
		public static readonly Color ZebraDark = new(0.0f, 0.0f, 0.0f, 0.08f);

		// Type badge colors
		public static readonly Color TypeInt = new(0.5f, 0.8f, 1f, 1f);         // Light blue
		public static readonly Color TypeFloat = new(1f, 0.8f, 0.5f, 1f);       // Light orange
		public static readonly Color TypeString = new(0.8f, 1f, 0.5f, 1f);      // Light green
		public static readonly Color TypeBool = new(0.85f, 0.6f, 1f, 1f);       // Purple
		public static readonly Color TypeColor = new(1f, 0.6f, 0.85f, 1f);      // Pink
		public static readonly Color TypeVector = new(0.5f, 1f, 0.9f, 1f);      // Cyan
		public static readonly Color TypeQuaternion = new(1f, 1f, 0.5f, 1f);    // Yellow
		public static readonly Color TypeTransform = new(1f, 0.55f, 0.55f, 1f); // Red
		public static readonly Color TypeUnknown = Color.white;

		// UI colors
		public static readonly Color HeaderBackground = new(0.13f, 0.13f, 0.13f, 1f);
		public static readonly Color FooterBackground = new(0.13f, 0.13f, 0.13f, 1f);
		public static readonly Color PanelBackground = new(0.2f, 0.2f, 0.2f, 0.5f);
		public static readonly Color TabActiveBackground = new(0.35f, 0.35f, 0.35f, 1f);
		public static readonly Color TabInactiveBackground = new(0.25f, 0.25f, 0.25f, 1f);
		public static readonly Color TabActiveBorder = new(0.4f, 0.6f, 1f, 1f);
		public static readonly Color RowBorder = new(0.3f, 0.3f, 0.3f, 0.5f);
		public static readonly Color SubtleText = new(0.8f, 0.8f, 0.8f, 1f);
		public static readonly Color ValueText = new(0.9f, 0.9f, 0.9f, 1f);
		public static readonly Color WarningText = new(1f, 0.8f, 0.2f, 1f);
		public static readonly Color DangerBackground = new(0.8f, 0.4f, 0.4f, 0.8f);
		public static readonly Color SuccessBackground = new(0.2f, 0.7f, 0.2f, 0.8f);
		public static readonly Color TrackingActiveBackground = new(0.2f, 0.7f, 0.2f, 0.8f);
		public static readonly Color TrackingInactiveBackground = new(0.5f, 0.5f, 0.5f, 0.6f);
		public static readonly Color BadgeBackground = new(0.4f, 0.4f, 0.4f, 0.3f);
		public static readonly Color UpdateCountBackground = new(0.3f, 0.5f, 0.7f, 0.3f);
		public static readonly Color UpdateCountText = new(0.7f, 0.9f, 1f, 1f);

		/// <summary>
		/// Returns the zebra stripe color for a given row index.
		/// </summary>
		public static Color GetZebraColor(int index)
		{
			return (index % 2 == 0) ? ZebraDark : ZebraLight;
		}

		/// <summary>
		/// Returns the display color for a given type string.
		/// </summary>
		public static Color GetTypeColor(string type)
		{
			if (string.IsNullOrEmpty(type)) return TypeUnknown;

			return type.ToLower() switch
			{
				"int"                               => TypeInt,
				"float"                             => TypeFloat,
				"string"                            => TypeString,
				"bool"                              => TypeBool,
				"color"                             => TypeColor,
				"vector2" or "vector3" or "vector4" => TypeVector,
				"quaternion"                        => TypeQuaternion,
				"transform"                         => TypeTransform,
				_                                   => TypeUnknown
			};
		}
	}
}