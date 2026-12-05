using System.IO;
using UnityEditor;
using UnityEngine;

namespace Unsteady.Audio.EditorTools
{
    static class BibliotecaSuneteMenu
    {
        const string Cale = "Assets/Resources/Sunete/BibliotecaSunete.asset";

        [MenuItem("Unsteady/Utilitare/Biblioteca de sunete (creează / selectează)")]
        static void Deschide()
        {
            var b = AssetDatabase.LoadAssetAtPath<BibliotecaSunete>(Cale);
            if (b == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Cale));
                b = ScriptableObject.CreateInstance<BibliotecaSunete>();
                AssetDatabase.CreateAsset(b, Cale);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = b;
            EditorGUIUtility.PingObject(b);
        }
    }
}
