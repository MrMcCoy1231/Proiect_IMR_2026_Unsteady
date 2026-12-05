using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unsteady.Flux;
using Unsteady.Tabla;
using Unsteady.Tastatura;
using Unsteady.UI;

namespace Unsteady.Joc.EditorTools
{
    /// <summary>
    /// Unsteady → 14: pune modul „Testează-ți mâna” în SampleScene:
    ///  - „Joc_Sarma” (SarmaJoc), deasupra tastaturii, cu START în stânga jucătorului;
    ///  - „Testeaza_Mana” (TestMainaFlow), legat de PanouFlux, meniul de start și tablă.
    /// Se poate rula de mai multe ori: refolosește obiectele existente.
    /// </summary>
    static class TestManaBuilder
    {
        const string Scena = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Unsteady/14. Modul Testează-ți mâna (spirală + sârmă) în SampleScene")]
        static void Construieste()
        {
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Unsteady", "Ieși din Play mai întâi.", "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scena = EditorSceneManager.OpenScene(Scena, OpenSceneMode.Single);

            var panou = Object.FindAnyObjectByType<PanouFlux>(FindObjectsInactive.Include);
            var meniu = Object.FindAnyObjectByType<StartMenu>(FindObjectsInactive.Include);
            var tabla = Object.FindAnyObjectByType<TablaScris>(FindObjectsInactive.Include);
            var tast = Object.FindAnyObjectByType<TastaturaFunctionala>(FindObjectsInactive.Include);
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();

            // ---- sârma ----
            var sarma = Object.FindAnyObjectByType<SarmaJoc>(FindObjectsInactive.Include);
            if (sarma == null)
            {
                var go = new GameObject("Joc_Sarma");
                Undo.RegisterCreatedObjectUndo(go, "Joc_Sarma");
                sarma = go.AddComponent<SarmaJoc>();
            }
            if (tast != null)
            {
                Vector3 baza = tast.transform.position;
                var r = tast.GetComponentInChildren<Renderer>();
                if (r != null) baza = new Vector3(r.bounds.center.x, r.bounds.min.y, r.bounds.center.z);   // pe masă, sub tastatură
                Vector3 inainte = cam != null ? baza - cam.transform.position : Vector3.forward;
                inainte.y = 0f;
                if (inainte.sqrMagnitude < 1e-4f) inainte = Vector3.forward;
                sarma.transform.SetPositionAndRotation(baza + Vector3.up * sarma.inaltimeStalpi, Quaternion.LookRotation(inainte.normalized, Vector3.up));
            }

            // ---- fluxul ----
            var flux = Object.FindAnyObjectByType<TestMainaFlow>(FindObjectsInactive.Include);
            if (flux == null)
            {
                var go = new GameObject("Testeaza_Mana");
                Undo.RegisterCreatedObjectUndo(go, "Testeaza_Mana");
                flux = go.AddComponent<TestMainaFlow>();
            }
            flux.panou = panou; flux.meniu = meniu; flux.tabla = tabla; flux.sarma = sarma;
            EditorUtility.SetDirty(flux); EditorUtility.SetDirty(sarma.transform);

            EditorSceneManager.MarkSceneDirty(scena);
            EditorSceneManager.SaveScene(scena);
            Selection.activeObject = sarma.gameObject;
            string lipsa = (panou ? "" : " PanouFlux") + (meniu ? "" : " StartMenu") + (tabla ? "" : " TablaScris") + (tast ? "" : " Tastatura");
            EditorUtility.DisplayDialog("Unsteady",
                "Gata: Joc_Sarma " + (tast ? "deasupra tastaturii" : "(poziționează-l manual pe masă)") +
                " și Testeaza_Mana legat de panou, meniu și tablă. Scena e salvată." +
                (lipsa.Length > 0 ? "\nLipsesc:" + lipsa : "") +
                "\n\nÎn Play: butonul „Testează-ți mâna” din meniu.", "OK");
        }
    }
}
