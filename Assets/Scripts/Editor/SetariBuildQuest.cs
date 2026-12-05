using UnityEditor;
using UnityEngine;

namespace Unsteady.EditorTools
{
    /// Setările de build pentru Quest: Android minim 12L (API 32), țintă Android 14 (API 34).
    /// Cu minimul 32, APK-ul se instalează și pe căștile care nu au Horizon OS v76+.
    public static class SetariBuildQuest
    {
        [MenuItem("Unsteady/Utilitare/Setări build Quest (Android minim API 32, țintă 34)")]
        static void Aplica()
        {
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;
            // MeshCollider-ele fixe (pereți, electrocasnice) se gătesc la build, nu la încărcarea scenei pe cască
            PlayerSettings.bakeCollisionMeshes = true;
            // Numele pachetului propriu: cel din șablonul VR (com.DefaultCompany.VRTemplate) îl au toți cei care au pornit
            // de la același șablon, iar casca refuză să-l instaleze peste aplicația altcuiva.
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.unsteady.imr");
            PlayerSettings.companyName = "Unsteady";
            AssetDatabase.SaveAssets();
            string msg = $"Android: minim API {(int)PlayerSettings.Android.minSdkVersion}, țintă API {(int)PlayerSettings.Android.targetSdkVersion}; collidere pre-gătite: {PlayerSettings.bakeCollisionMeshes}; pachet: {PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android)}.";
            Debug.Log("[Unsteady] " + msg);
            EditorUtility.DisplayDialog("Unsteady", msg, "OK");
        }
    }
}
