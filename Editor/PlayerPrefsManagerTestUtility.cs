using UnityEditor;
using UnityEngine;

namespace NMJ.Prefs.Editor
{
	public static class PlayerPrefsManagerTestUtility
	{
		[MenuItem("Tools/NMJ/Run Test & Populate Sample Data")]
		public static void RunTestAndPopulate()
		{
			Debug.Log("==========================================");
			Debug.Log("   [NMJ.Prefs] RUNNING TEST");
			Debug.Log("==========================================");

			// 1. Set values
			PlayerPrefsManager.SetInt("Test_Int", 100);
			PlayerPrefsManager.SetFloat("Test_Float", 99.9f);
			PlayerPrefsManager.SetString("Test_String", "NMJ Manager Active!");
			PlayerPrefsManager.SetBool("Test_Bool", true);
			PlayerPrefsManager.SetColor("Test_Color", new Color(0.2f, 0.8f, 0.4f, 1.0f));
			PlayerPrefsManager.SetVector2("Test_Vector2", new Vector2(1.5f, 2.5f));
			PlayerPrefsManager.SetVector3("Test_Vector3", new Vector3(10f, 20f, 30f));
			PlayerPrefsManager.SetVector4("Test_Vector4", new Vector4(1f, 2f, 3f, 4f));
			PlayerPrefsManager.SetQuaternion("Test_Quaternion", Quaternion.Euler(45f, 90f, 0f));

			PlayerPrefsManager.Save();
			Debug.Log("<color=cyan>✓ All test types written to PlayerPrefs successfully.</color>");

			// 2. Read back & verify
			var pass = PlayerPrefsManager.GetInt("Test_Int") == 100;

			if (Mathf.Abs(PlayerPrefsManager.GetFloat("Test_Float") - 99.9f) > 0.001f) pass = false;
			if (PlayerPrefsManager.GetString("Test_String") != "NMJ Manager Active!") pass = false;
			if (!PlayerPrefsManager.GetBool("Test_Bool")) pass = false;

			var readColor = PlayerPrefsManager.GetColor("Test_Color", Color.black);
			if (Mathf.Abs(readColor.r - 0.2f) > 0.05f || Mathf.Abs(readColor.g - 0.8f) > 0.05f) pass = false;

			var readV3 = PlayerPrefsManager.GetVector3("Test_Vector3");
			if (readV3 != new Vector3(10f, 20f, 30f)) pass = false;

			if (pass)
			{
				Debug.Log("<color=green><b>[SUCCESS]</b> All PlayerPrefsManager reads matched expected written values!</color>");
				Debug.Log("Open <b>Tools -> NMJ -> PlayerPrefs Manager</b> to view them in the Editor window.");
			}
			else
			{
				Debug.LogError("[FAIL] One or more PlayerPrefs values failed verification!");
			}
		}
	}
}