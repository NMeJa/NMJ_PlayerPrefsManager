using System.Diagnostics.CodeAnalysis;
using UnityEngine;

namespace Elinis.PlayerPrefsManager.Runtime
{
	/// <summary>
	/// Showcase and test script for Elinis.PlayerPrefsManager.
	/// Attach this script to a GameObject in your scene or use ContextMenu commands in the Inspector.
	/// </summary>
	public class PlayerPrefsManagerDemo : MonoBehaviour
	{
		[Header("Sample Inputs")]

		public string sampleString = "Hello Elinis!";
		public int sampleInt = 42;
		public float sampleFloat = 3.14159f;
		public bool sampleBool = true;
		public Color sampleColor = Color.cyan;
		public Vector2 sampleVector2 = new(10.5f, -5.2f);
		public Vector3 sampleVector3 = new(1f, 2f, 3f);
		public Vector4 sampleVector4 = new(0.1f, 0.2f, 0.3f, 0.4f);
		public Quaternion sampleQuaternion = Quaternion.Euler(0f, 90f, 0f);
		public Transform sampleTransformTarget;

		[Header("Demo Settings")]

		public bool showOnGUI = true;

		private void Start()
		{
			Debug.Log("[PlayerPrefsManagerDemo] Script ready. Use the OnGUI buttons or Inspector ContextMenu to test.");
		}

		[ContextMenu("Save Sample PlayerPrefs")]
		public void SaveSamplePrefs()
		{
			Debug.Log("--- [Elinis.PlayerPrefsManager] Saving Sample Prefs ---");

			PlayerPrefsManager.SetInt("Demo_Int", sampleInt);
			PlayerPrefsManager.SetFloat("Demo_Float", sampleFloat);
			PlayerPrefsManager.SetString("Demo_String", sampleString);
			PlayerPrefsManager.SetBool("Demo_Bool", sampleBool);
			PlayerPrefsManager.SetColor("Demo_Color", sampleColor);
			PlayerPrefsManager.SetVector2("Demo_Vector2", sampleVector2);
			PlayerPrefsManager.SetVector3("Demo_Vector3", sampleVector3);
			PlayerPrefsManager.SetVector4("Demo_Vector4", sampleVector4);
			PlayerPrefsManager.SetQuaternion("Demo_Quaternion", sampleQuaternion);

			PlayerPrefsManager.SetTransform("Demo_Transform", sampleTransformTarget ? sampleTransformTarget : transform);

			PlayerPrefsManager.Save();
			Debug.Log("<color=green>[PlayerPrefsManagerDemo] All sample prefs saved successfully!</color>");
		}

		[ContextMenu("Load & Print Sample PlayerPrefs")]
		[SuppressMessage("ReSharper", "SuggestVarOrType_BuiltInTypes")]
		[SuppressMessage("ReSharper", "SuggestVarOrType_SimpleTypes")]
		public void LoadAndPrintSamplePrefs()
		{
			Debug.Log("--- [Elinis.PlayerPrefsManager] Reading Sample Prefs ---");

			int iVal = PlayerPrefsManager.GetInt("Demo_Int");
			float fVal = PlayerPrefsManager.GetFloat("Demo_Float");
			string sVal = PlayerPrefsManager.GetString("Demo_String");
			bool bVal = PlayerPrefsManager.GetBool("Demo_Bool");
			Color cVal = PlayerPrefsManager.GetColor("Demo_Color", Color.white);
			Vector2 v2Val = PlayerPrefsManager.GetVector2("Demo_Vector2");
			Vector3 v3Val = PlayerPrefsManager.GetVector3("Demo_Vector3");
			Vector4 v4Val = PlayerPrefsManager.GetVector4("Demo_Vector4");
			Quaternion qVal = PlayerPrefsManager.GetQuaternion("Demo_Quaternion");
			PlayerPrefsManager.TransformData tVal = PlayerPrefsManager.GetTransformData("Demo_Transform");

			Debug.Log($"<b>Int</b> ('Demo_Int'): {iVal} | Type: {PlayerPrefsManager.GetValueType("Demo_Int")}");
			Debug.Log($"<b>Float</b> ('Demo_Float'): {fVal} | Type: {PlayerPrefsManager.GetValueType("Demo_Float")}");
			Debug.Log($"<b>String</b> ('Demo_String'): \"{sVal}\" | Type: {PlayerPrefsManager.GetValueType("Demo_String")}");
			Debug.Log($"<b>Bool</b> ('Demo_Bool'): {bVal} | Type: {PlayerPrefsManager.GetValueType("Demo_Bool")}");
			Debug.Log($"<b>Color</b> ('Demo_Color'): {cVal} | Display: {PlayerPrefsManager.GetAdvancedValueString("Demo_Color")}");
			Debug.Log($"<b>Vector2</b> ('Demo_Vector2'): {v2Val} | Display: {PlayerPrefsManager.GetAdvancedValueString("Demo_Vector2")}");
			Debug.Log($"<b>Vector3</b> ('Demo_Vector3'): {v3Val} | Display: {PlayerPrefsManager.GetAdvancedValueString("Demo_Vector3")}");
			Debug.Log($"<b>Vector4</b> ('Demo_Vector4'): {v4Val} | Display: {PlayerPrefsManager.GetAdvancedValueString("Demo_Vector4")}");
			Debug.Log($"<b>Quaternion</b> ('Demo_Quaternion'): {qVal.eulerAngles} | Display: {PlayerPrefsManager.GetAdvancedValueString("Demo_Quaternion")}");
			Debug.Log($"<b>Transform</b> ('Demo_Transform'): Pos={tVal.position}, Rot={tVal.rotation.eulerAngles}, Scale={tVal.scale}");
		}

		[ContextMenu("Delete Sample PlayerPrefs")]
		public void DeleteSamplePrefs()
		{
			Debug.Log("--- [Elinis.PlayerPrefsManager] Deleting Sample Prefs ---");

			string[] keysToDelete =
			{
				"Demo_Int", "Demo_Float", "Demo_String", "Demo_Bool",
				"Demo_Color", "Demo_Vector2", "Demo_Vector3", "Demo_Vector4",
				"Demo_Quaternion", "Demo_Transform"
			};

			foreach (var key in keysToDelete)
			{
				PlayerPrefsManager.DeleteKey(key);
			}

			PlayerPrefsManager.Save();
			Debug.Log("<color=yellow>[PlayerPrefsManagerDemo] All sample prefs deleted successfully!</color>");
		}

		private void OnGUI()
		{
			if (!showOnGUI) return;

			GUILayout.BeginArea(new Rect(10, 10, 260, 220), "Elinis PlayerPrefs Demo", GUI.skin.window);
			GUILayout.Space(10);

			if (GUILayout.Button("Save Sample Prefs", GUILayout.Height(35)))
			{
				SaveSamplePrefs();
			}

			if (GUILayout.Button("Load & Print Sample Prefs", GUILayout.Height(35)))
			{
				LoadAndPrintSamplePrefs();
			}

			if (GUILayout.Button("Delete Sample Prefs", GUILayout.Height(35)))
			{
				DeleteSamplePrefs();
			}

			GUILayout.Space(5);
			GUILayout.Label("Check Unity Console or open:", GUI.skin.label);
			GUILayout.Label("Tools > Elinis > PlayerPrefs Manager", GUI.skin.label);

			GUILayout.EndArea();
		}
	}
}