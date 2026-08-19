using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NMJ.Prefs
{
	/// <summary>
	/// Unified PlayerPrefs manager supporting extended types beyond int/float/string.
	/// Uses an "_ept" suffix to track type metadata automatically.
	/// </summary>
	public static class PlayerPrefsManager
	{
		/// <summary>
		/// Suffix appended to keys to store their type metadata. The letters are a leftover of an
		/// earlier name for this package and are deliberately frozen: the suffix is written into
		/// real user data (registry values on Windows, plist/xml entries elsewhere), so changing it
		/// would orphan every pref already written by a shipped build.
		/// </summary>
		private const string TypeSuffix = "_ept";

		private const string UnknownType = "unknown";
		private const string BooleanType = "bool";
		private const string IntType = "int";
		private const string FloatType = "float";
		private const string StringType = "string";
		private const string ColorType = "color";
		private const string Vector2Type = "vector2";
		private const string Vector3Type = "vector3";
		private const string Vector4Type = "vector4";
		private const string QuaternionType = "quaternion";
		private const string VectorXEnding = "_x";
		private const string VectorYEnding = "_y";
		private const string VectorZEnding = "_z";
		private const string VectorWEnding = "_w";
		private const string TransformType = "transform";
		private const string PositionXEnding = "_px";
		private const string PositionYEnding = "_py";
		private const string PositionZEnding = "_pz";
		private const string RotationXEnding = "_rx";
		private const string RotationYEnding = "_ry";
		private const string RotationZEnding = "_rz";
		private const string RotationWEnding = "_rw";
		private const string LocalScaleXEnding = "_sx";
		private const string LocalScaleYEnding = "_sy";
		private const string LocalScaleZEnding = "_sz";

		public struct TransformData
		{
			public Vector3 position;
			public Quaternion rotation;
			public Vector3 scale;
		}

#region Bool

		public static void SetBool(string key, bool value)
		{
			PlayerPrefs.SetInt(key, value ? 1 : 0);
			PlayerPrefs.SetString(key + TypeSuffix, BooleanType);
		}

		public static bool GetBool(string key, bool defaultValue = false)
		{
			var resolvedType = GetValueType(key);
			if (resolvedType != BooleanType && resolvedType != UnknownType) return defaultValue;
			return PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) == 1;
		}

#endregion

#region Int

		public static void SetInt(string key, int value)
		{
			PlayerPrefs.SetInt(key, value);
			PlayerPrefs.SetString(key + TypeSuffix, IntType);
		}

		public static int GetInt(string key, int defaultValue = 0)
		{
			return PlayerPrefs.GetInt(key, defaultValue);
		}

#endregion

#region Float

		public static void SetFloat(string key, float value)
		{
			PlayerPrefs.SetFloat(key, value);
			PlayerPrefs.SetString(key + TypeSuffix, FloatType);
		}

		public static float GetFloat(string key, float defaultValue = 0f)
		{
			return PlayerPrefs.GetFloat(key, defaultValue);
		}

#endregion

#region String

		public static void SetString(string key, string value)
		{
			PlayerPrefs.SetString(key, value);
			PlayerPrefs.SetString(key + TypeSuffix, StringType);
		}

		public static string GetString(string key, string defaultValue = "")
		{
			return PlayerPrefs.GetString(key, defaultValue);
		}

#endregion

#region Color

		public static void SetColor(string key, Color value)
		{
			var colorString = ColorUtility.ToHtmlStringRGBA(value);
			PlayerPrefs.SetString(key, colorString);
			PlayerPrefs.SetString(key + TypeSuffix, ColorType);
		}

		public static Color GetColor(string key, Color defaultValue)
		{
			var colorString = PlayerPrefs.GetString(key, ColorUtility.ToHtmlStringRGBA(defaultValue));
			if (!colorString.StartsWith("#")) colorString = "#" + colorString;
			return ColorUtility.TryParseHtmlString(colorString, out var color) ? color : defaultValue;
		}

#endregion

#region Vector2

		public static void SetVector2(string key, Vector2 value)
		{
			PlayerPrefs.SetFloat(key + VectorXEnding, value.x);
			PlayerPrefs.SetFloat(key + VectorYEnding, value.y);
			PlayerPrefs.SetString(key + TypeSuffix, Vector2Type);
		}

		public static Vector2 GetVector2(string key, Vector2 defaultValue = default)
		{
			return new Vector2(
							   PlayerPrefs.GetFloat(key + VectorXEnding, defaultValue.x),
							   PlayerPrefs.GetFloat(key + VectorYEnding, defaultValue.y)
							  );
		}

#endregion

#region Vector3

		public static void SetVector3(string key, Vector3 value)
		{
			PlayerPrefs.SetFloat(key + VectorXEnding, value.x);
			PlayerPrefs.SetFloat(key + VectorYEnding, value.y);
			PlayerPrefs.SetFloat(key + VectorZEnding, value.z);
			PlayerPrefs.SetString(key + TypeSuffix, Vector3Type);
		}

		public static Vector3 GetVector3(string key, Vector3 defaultValue = default)
		{
			return new Vector3(
							   PlayerPrefs.GetFloat(key + VectorXEnding, defaultValue.x),
							   PlayerPrefs.GetFloat(key + VectorYEnding, defaultValue.y),
							   PlayerPrefs.GetFloat(key + VectorZEnding, defaultValue.z)
							  );
		}

#endregion

#region Vector4

		public static void SetVector4(string key, Vector4 value)
		{
			PlayerPrefs.SetFloat(key + VectorXEnding, value.x);
			PlayerPrefs.SetFloat(key + VectorYEnding, value.y);
			PlayerPrefs.SetFloat(key + VectorZEnding, value.z);
			PlayerPrefs.SetFloat(key + VectorWEnding, value.w);
			PlayerPrefs.SetString(key + TypeSuffix, Vector4Type);
		}

		public static Vector4 GetVector4(string key, Vector4 defaultValue = default)
		{
			return new Vector4(
							   PlayerPrefs.GetFloat(key + VectorXEnding, defaultValue.x),
							   PlayerPrefs.GetFloat(key + VectorYEnding, defaultValue.y),
							   PlayerPrefs.GetFloat(key + VectorZEnding, defaultValue.z),
							   PlayerPrefs.GetFloat(key + VectorWEnding, defaultValue.w)
							  );
		}

#endregion

#region Quaternion

		public static void SetQuaternion(string key, Quaternion value)
		{
			PlayerPrefs.SetFloat(key + VectorXEnding, value.x);
			PlayerPrefs.SetFloat(key + VectorYEnding, value.y);
			PlayerPrefs.SetFloat(key + VectorZEnding, value.z);
			PlayerPrefs.SetFloat(key + VectorWEnding, value.w);
			PlayerPrefs.SetString(key + TypeSuffix, QuaternionType);
		}

		public static Quaternion GetQuaternion(string key, Quaternion defaultValue = default)
		{
			if (defaultValue.Equals(default)) defaultValue = Quaternion.identity;
			return new Quaternion(
								  PlayerPrefs.GetFloat(key + VectorXEnding, defaultValue.x),
								  PlayerPrefs.GetFloat(key + VectorYEnding, defaultValue.y),
								  PlayerPrefs.GetFloat(key + VectorZEnding, defaultValue.z),
								  PlayerPrefs.GetFloat(key + VectorWEnding, defaultValue.w)
								 );
		}

#endregion

#region Transform

		public static void SetTransform(string key, Transform value)
		{
			PlayerPrefs.SetFloat(key + PositionXEnding, value.position.x);
			PlayerPrefs.SetFloat(key + PositionYEnding, value.position.y);
			PlayerPrefs.SetFloat(key + PositionZEnding, value.position.z);

			PlayerPrefs.SetFloat(key + RotationXEnding, value.rotation.x);
			PlayerPrefs.SetFloat(key + RotationYEnding, value.rotation.y);
			PlayerPrefs.SetFloat(key + RotationZEnding, value.rotation.z);
			PlayerPrefs.SetFloat(key + RotationWEnding, value.rotation.w);

			PlayerPrefs.SetFloat(key + LocalScaleXEnding, value.localScale.x);
			PlayerPrefs.SetFloat(key + LocalScaleYEnding, value.localScale.y);
			PlayerPrefs.SetFloat(key + LocalScaleZEnding, value.localScale.z);

			PlayerPrefs.SetString(key + TypeSuffix, TransformType);
		}

		public static TransformData GetTransformData(string key, Transform defaultValue = null)
		{
			var data = new TransformData();

			var defaultPos = defaultValue ? defaultValue.position : Vector3.zero;
			var defaultRot = defaultValue ? defaultValue.rotation : Quaternion.identity;
			var defaultScale = defaultValue ? defaultValue.localScale : Vector3.one;

			data.position = new Vector3(
										PlayerPrefs.GetFloat(key + PositionXEnding, defaultPos.x),
										PlayerPrefs.GetFloat(key + PositionYEnding, defaultPos.y),
										PlayerPrefs.GetFloat(key + PositionZEnding, defaultPos.z)
									   );

			data.rotation = new Quaternion(
										   PlayerPrefs.GetFloat(key + RotationXEnding, defaultRot.x),
										   PlayerPrefs.GetFloat(key + RotationYEnding, defaultRot.y),
										   PlayerPrefs.GetFloat(key + RotationZEnding, defaultRot.z),
										   PlayerPrefs.GetFloat(key + RotationWEnding, defaultRot.w)
										  );

			data.scale = new Vector3(
									 PlayerPrefs.GetFloat(key + LocalScaleXEnding, defaultScale.x),
									 PlayerPrefs.GetFloat(key + LocalScaleYEnding, defaultScale.y),
									 PlayerPrefs.GetFloat(key + LocalScaleZEnding, defaultScale.z)
									);

			return data;
		}

		public static void LoadTransform(string key, Transform targetTransform, Transform defaultValue = null)
		{
			var data = GetTransformData(key, defaultValue);
			targetTransform.position = data.position;
			targetTransform.rotation = data.rotation;
			targetTransform.localScale = data.scale;
		}

#endregion

#region Type Utilities

		/// <summary>
		/// Gets the advanced type string for a key. Checks new _ept suffix first, then legacy "type" suffix.
		/// Returns "unknown" if no type metadata is found.
		/// </summary>
		public static string GetValueType(string key)
		{
			// Check new suffix first
			var type = PlayerPrefs.GetString(key + TypeSuffix, string.Empty);
			return !string.IsNullOrEmpty(type) ? type : UnknownType;
		}

		public static bool ValidateType(string key, string expectedType)
		{
			var actualType = GetValueType(key);
			return actualType == expectedType || actualType == UnknownType;
		}

		/// <summary>
		/// Returns true if a key name looks like an internal metadata key (type suffix or component subkey).
		/// Used by the editor to filter out metadata keys from display.
		/// </summary>
		public static bool IsMetadataKey(string key) => key.EndsWith(TypeSuffix);

		/// <summary>
		/// Returns true if a key name is a component subkey of an advanced type (e.g., key_x, key_py, etc.)
		/// </summary>
		public static bool IsComponentKey(string key)
		{
			return AllComponentSuffixes.Where(key.EndsWith)
									   .Select(suffix => key[..^suffix.Length])
									   .Select(GetValueType)
									   .Any(type => type != UnknownType);
		}

		/// <summary>
		/// Single source of truth for "which type strings does this class understand", and for
		/// composite types, which key suffixes their components live under. Scalar types
		/// (bool/int/float/string/color) aren't in ComponentSuffixesByType - they store their
		/// value directly at the base key, nothing to enumerate.
		/// </summary>
		private static readonly Dictionary<string, string[]> ComponentSuffixesByType = new()
		{
			[Vector2Type] = new[] { VectorXEnding, VectorYEnding },
			[Vector3Type] = new[] { VectorXEnding, VectorYEnding, VectorZEnding },
			[Vector4Type] = new[] { VectorXEnding, VectorYEnding, VectorZEnding, VectorWEnding },
			[QuaternionType] = new[] { VectorXEnding, VectorYEnding, VectorZEnding, VectorWEnding },
			[TransformType] = new[]
			{
				PositionXEnding, PositionYEnding, PositionZEnding,
				RotationXEnding, RotationYEnding, RotationZEnding, RotationWEnding,
				LocalScaleXEnding, LocalScaleYEnding, LocalScaleZEnding
			}
		};

		private static readonly HashSet<string> KnownTypes = new(ComponentSuffixesByType.Keys)
		{
			BooleanType, IntType, FloatType, StringType, ColorType
		};

		/// <summary>Every component suffix across every composite type, flattened once. Used
		/// anywhere we need to probe "does something under this key exist" without already
		/// knowing which composite type (if any) it is.</summary>
		private static readonly string[] AllComponentSuffixes =
			ComponentSuffixesByType.Values.SelectMany(s => s).Distinct().ToArray();

		private static bool IsKnownType(string type) => KnownTypes.Contains(type);

		/// <summary>
		/// Gets the display-friendly value string for an advanced type key.
		/// </summary>
		public static string GetAdvancedValueString(string key)
		{
			var type = GetValueType(key);
			switch (type)
			{
				case BooleanType:
					return GetBool(key) ? "True" : "False";
				case IntType:
					return GetInt(key).ToString();
				case FloatType:
					return GetFloat(key).ToString("F4");
				case StringType:
					return GetString(key);
				case ColorType:
					var c = GetColor(key, Color.black);
					return $"RGBA({c.r:F2}, {c.g:F2}, {c.b:F2}, {c.a:F2})";
				case Vector2Type:
					var v2 = GetVector2(key);
					return $"({v2.x:F2}, {v2.y:F2})";
				case Vector3Type:
					var v3 = GetVector3(key);
					return $"({v3.x:F2}, {v3.y:F2}, {v3.z:F2})";
				case Vector4Type:
					var v4 = GetVector4(key);
					return $"({v4.x:F2}, {v4.y:F2}, {v4.z:F2}, {v4.w:F2})";
				case QuaternionType:
					var q = GetQuaternion(key);
					return $"({q.x:F2}, {q.y:F2}, {q.z:F2}, {q.w:F2})";
				case TransformType:
					var td = GetTransformData(key);
					return $"P({td.position.x:F1},{td.position.y:F1},{td.position.z:F1}) R({td.rotation.eulerAngles.x:F0},{td.rotation.eulerAngles.y:F0},{td.rotation.eulerAngles.z:F0}) S({td.scale.x:F1},{td.scale.y:F1},{td.scale.z:F1})";
				default:
					return PlayerPrefs.GetString(key, PlayerPrefs.GetInt(key, 0).ToString());
			}
		}

		/// <summary>
		/// Resolves a single raw storage key (as read from PlayerPrefsStorageAccessor) into
		/// display information, transparently consolidating AdvancedPlayerPrefs composite types
		/// (vectors, quaternions, transforms) into one logical entry and falling back to raw
		/// int/float/string detection for prefs written directly via UnityEngine.PlayerPrefs.
		/// 
		/// This is the single source of truth used by every tab in the editor window (All, Pin,
		/// Live, Notifications, Category), so they all agree on what a given key "is" and how it
		/// should be displayed.
		/// </summary>
		/// <param name="rawKey">A raw key exactly as reported by the storage accessor.</param>
		/// <param name="preferAdvanced">
		/// When true, component subkeys (key_x, key_py, ...) are hidden (folded into their base
		/// key), and the base key is reported with its decoded type/value. When false, component
		/// subkeys are reported individually as raw float values instead - useful for a "raw"
		/// power-user view of exactly what's in storage. Type-metadata keys (key_ept) are always
		/// hidden in both modes; they're never a meaningful standalone entry.
		/// </param>
		/// <param name="type">
		/// When this method returns true, contains the resolved display type for the entry,
		/// such as "int", "float", "string", "bool", "vector3", "transform", or "unknown".
		/// </param>
		/// <param name="displayValue">
		/// When this method returns true, contains the formatted value string that should be
		/// shown in the editor UI for this entry.
		/// </param>
		/// <returns>False if this key shouldn't be listed as its own row at all.</returns>
		public static bool TryResolveDisplayEntry(string rawKey, bool preferAdvanced, out string type, out string displayValue)
		{
			type = UnknownType;
			displayValue = string.Empty;

			if (string.IsNullOrEmpty(rawKey)) return false;
			if (IsMetadataKey(rawKey)) return false;

			if (preferAdvanced)
			{
				if (IsComponentKey(rawKey)) return false;

				var advType = GetValueType(rawKey);
				if (advType != UnknownType)
				{
					type = advType;
					displayValue = GetAdvancedValueString(rawKey);
					return true;
				}
			}
			else
			{
				// Raw mode: composite types with no value of their own at the base key (vectors,
				// quaternions, transforms) are skipped here - their components are listed
				// individually instead. Scalar advanced types (bool/color/int/float/string) DO
				// have a real value at the base key, so let the raw fallback below report them.
				var advType = GetValueType(rawKey);
				if (ComponentSuffixesByType.ContainsKey(advType))
					return false;
			}

			if (!PlayerPrefs.HasKey(rawKey)) return false;

			var i = PlayerPrefs.GetInt(rawKey, int.MinValue);
			if (i != int.MinValue)
			{
				type = IntType;
				displayValue = i.ToString();
				return true;
			}

			var f = PlayerPrefs.GetFloat(rawKey, float.MinValue);
			if (Mathf.Abs(f - float.MinValue) > 0.0001f)
			{
				type = FloatType;
				displayValue = f.ToString("R");
				return true;
			}

			var s = PlayerPrefs.GetString(rawKey, "__NULL__");
			if (s == "__NULL__") return false;
			type = StringType;
			displayValue = s;
			return true;
		}

		/// <summary>
		/// If <paramref name="rawKey"/> is a component subkey of an advanced type (e.g. "myVec_x"),
		/// returns the owning logical key (e.g. "myVec"). Otherwise, returns <paramref name="rawKey"/>
		/// unchanged. Used to keep change-tracking/history keyed by the logical pref instead of
		/// fragmenting a single vector/quaternion/transform change into several unrelated entries.
		/// </summary>
		public static string GetTrackingKey(string rawKey)
		{
			if (string.IsNullOrEmpty(rawKey) || IsMetadataKey(rawKey)) return rawKey;

			foreach (var suffix in AllComponentSuffixes)
			{
				if (!rawKey.EndsWith(suffix)) continue;
				var baseKey = rawKey[..^suffix.Length];
				if (GetValueType(baseKey) != UnknownType) return baseKey;
			}

			return rawKey;
		}

#endregion

#region Delete / Has / Save

		public static void DeleteKey(string key)
		{
			var type = GetValueType(key);

			if (ComponentSuffixesByType.TryGetValue(type, out var suffixes))
			{
				foreach (var suffix in suffixes)
					PlayerPrefs.DeleteKey(key + suffix);
			}
			else
			{
				// A scalar known type (bool/int/float/string/color) stores its value directly at
				// the base key, so this alone covers it. For a genuinely unrecognized type (no
				// _ept metadata, e.g., a plain pref written via UnityEngine.PlayerPrefs directly),
				// also sweep every known component suffix as a safety net in case it turns out to
				// be leftover component data from a composite type written some other way.
				PlayerPrefs.DeleteKey(key);
				if (!IsKnownType(type)) DeleteComponentKeys(key);
			}

			// Delete type metadata (both new and legacy)
			PlayerPrefs.DeleteKey(key + TypeSuffix);
		}

		private static void DeleteComponentKeys(string key)
		{
			foreach (var suffix in AllComponentSuffixes)
			{
				if (PlayerPrefs.HasKey(key + suffix))
					PlayerPrefs.DeleteKey(key + suffix);
			}
		}

		public static void DeleteAll() => PlayerPrefs.DeleteAll();

		public static bool HasKey(string key)
		{
			if (PlayerPrefs.HasKey(key) || PlayerPrefs.HasKey(key + TypeSuffix)) return true;
			return AllComponentSuffixes.Any(suffix => PlayerPrefs.HasKey(key + suffix));
		}

		public static void Save() => PlayerPrefs.Save();

#endregion
	}
}