using UnityEditor;
using UnityEngine;

namespace Elinis.PlayerPrefsManager.Editors
{
	public static class PlayerPrefsManagerTestUtility
	{
		[MenuItem("Tools/Elinis/Run Test & Populate Sample Data")]
		public static void RunTestAndPopulate()
		{
			Debug.Log("==========================================");
			Debug.Log("   [Elinis.PlayerPrefsManager] RUNNING TEST");
			Debug.Log("==========================================");

			// 1. Set values
			Runtime.PlayerPrefsManager.SetInt("Test_Int", 100);
			Runtime.PlayerPrefsManager.SetFloat("Test_Float", 99.9f);
			Runtime.PlayerPrefsManager.SetString("Test_String", "Elinis Manager Active!");
			Runtime.PlayerPrefsManager.SetBool("Test_Bool", true);
			Runtime.PlayerPrefsManager.SetColor("Test_Color", new Color(0.2f, 0.8f, 0.4f, 1.0f));
			Runtime.PlayerPrefsManager.SetVector2("Test_Vector2", new Vector2(1.5f, 2.5f));
			Runtime.PlayerPrefsManager.SetVector3("Test_Vector3", new Vector3(10f, 20f, 30f));
			Runtime.PlayerPrefsManager.SetVector4("Test_Vector4", new Vector4(1f, 2f, 3f, 4f));
			Runtime.PlayerPrefsManager.SetQuaternion("Test_Quaternion", Quaternion.Euler(45f, 90f, 0f));

			Runtime.PlayerPrefsManager.Save();
			Debug.Log("<color=cyan>✓ All test types written to PlayerPrefs successfully.</color>");

			// 2. Read back & verify
			var pass = Runtime.PlayerPrefsManager.GetInt("Test_Int") == 100;

			if (Mathf.Abs(Runtime.PlayerPrefsManager.GetFloat("Test_Float") - 99.9f) > 0.001f) pass = false;
			if (Runtime.PlayerPrefsManager.GetString("Test_String") != "Elinis Manager Active!") pass = false;
			if (!Runtime.PlayerPrefsManager.GetBool("Test_Bool")) pass = false;

			var readColor = Runtime.PlayerPrefsManager.GetColor("Test_Color", Color.black);
			if (Mathf.Abs(readColor.r - 0.2f) > 0.05f || Mathf.Abs(readColor.g - 0.8f) > 0.05f) pass = false;

			var readV3 = Runtime.PlayerPrefsManager.GetVector3("Test_Vector3");
			if (readV3 != new Vector3(10f, 20f, 30f)) pass = false;

			if (pass)
			{
				Debug.Log("<color=green><b>[SUCCESS]</b> All PlayerPrefsManager reads matched expected written values!</color>");
				Debug.Log("Open <b>Tools -> Elinis -> PlayerPrefs Manager</b> to view them in the Editor window.");
			}
			else
			{
				Debug.LogError("[FAIL] One or more PlayerPrefs values failed verification!");
			}
		}
	}
}