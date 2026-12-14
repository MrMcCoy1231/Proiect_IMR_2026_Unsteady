using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using B = Unsteady.UI.EditorTools.TremorPanelBuilder;

namespace Unsteady.UI.EditorTools
{
    /// <summary>
    /// Unsteady → 15: pune istoricul rezultatelor în scena DESCHISĂ (nu deschide altă scenă):
    ///  - butonul „Istoric” în colțul din dreapta-sus al meniului de start (doar în scenă, prefab-ul MeniuStart rămâne neatins);
    ///  - panoul „PanouIstoric” (prefab în Assets/Prefabs/UI/), care apare în locul meniului.
    /// Salvarea în JSON nu are nevoie de nimic în scenă: Unsteady.Date.Istoric ascultă singur fluxurile.
    /// Se poate rula de mai multe ori: scoate întâi panoul și butonul vechi.
    /// </summary>
    static class PanouIstoricBuilder
    {
        const string PrefabPath = "Assets/Prefabs/UI/PanouIstoric.prefab";
        const string NumeButon = "Buton_Istoric";
        const float W = 900f, H = 600f;

        static readonly Color Bg = new Color(0.08f, 0.09f, 0.11f, 0.94f);
        static readonly Color Turcoaz = new Color32(0x3A, 0xA6, 0xA0, 0xFF);

        [MenuItem("Unsteady/15. Istoricul rezultatelor (buton + panou) în scena deschisă")]
        static void Construieste()
        {
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Unsteady", "Ieși din Play mai întâi.", "OK"); return; }

            var scena = EditorSceneManager.GetActiveScene();
            var meniu = Object.FindAnyObjectByType<StartMenu>(FindObjectsInactive.Include);
            if (meniu == null)
            {
                EditorUtility.DisplayDialog("Unsteady", "Nu am găsit meniul de start (StartMenu) în scena deschisă. Rulează întâi Unsteady → 3.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Unsteady",
                    $"Pun butonul „Istoric” și panoul istoricului în scena deschisă: {scena.name}.\nContinui?", "Da", "Nu"))
                return;

            // ---- curățenie: panoul și butonul de la o rulare trecută ----
            foreach (var radacina in scena.GetRootGameObjects())
                foreach (var vechi in radacina.GetComponentsInChildren<PanouIstoric>(true))
                    if (vechi != null) Undo.DestroyObjectImmediate(vechi.gameObject);
            foreach (var t in meniu.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name == NumeButon) Undo.DestroyObjectImmediate(t.gameObject);

            // ---- panoul ----
            var panou = ConstruiestePanou();
            panou.transform.SetPositionAndRotation(meniu.transform.position, meniu.transform.rotation);
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI")) AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
            PrefabUtility.SaveAsPrefabAssetAndConnect(panou.gameObject, PrefabPath, InteractionMode.UserAction);
            Undo.RegisterCreatedObjectUndo(panou.gameObject, "PanouIstoric");

            // legătura cu meniul e din scenă, deci o punem pe instanță, nu în prefab
            panou.meniu = meniu;
            PrefabUtility.RecordPrefabInstancePropertyModifications(panou);
            panou.gameObject.SetActive(false);   // apare doar la apăsarea butonului

            // ---- meniul de start mai lat, ca butonul să aibă colțul lui, departe de titlul „Unsteady” ----
            // (doar în scenă, ca override pe instanță; prefab-ul MeniuStart rămâne neatins)
            var rtMeniu = (RectTransform)meniu.transform;
            if (rtMeniu.sizeDelta.x < LatimeMeniu)
            {
                Undo.RecordObject(rtMeniu, "Meniul de start mai lat");
                rtMeniu.sizeDelta = new Vector2(LatimeMeniu, rtMeniu.sizeDelta.y);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rtMeniu);
            }
            float wM = rtMeniu.sizeDelta.x, hM = rtMeniu.sizeDelta.y;

            // ---- butonul din meniu: colțul din dreapta-sus, cu aceeași margine față de ambele laturi ----
            Transform parinte = meniu.mainPage != null ? meniu.mainPage.transform : meniu.transform;
            var marimeButon = new Vector2(170, 58);
            var pozButon = new Vector2(wM / 2f - Margine - marimeButon.x / 2f, hM / 2f - Margine - marimeButon.y / 2f);
            var buton = B.CreateButton(NumeButon, parinte, "Istoric", pozButon, marimeButon, out var eticheta);
            eticheta.fontSize = 26;
            ((Image)buton.targetGraphic).color = Turcoaz;
            UnityEventTools.AddPersistentListener(buton.onClick, panou.Arata);
            Undo.RegisterCreatedObjectUndo(buton.gameObject, "Buton Istoric");

            EditorUtility.SetDirty(panou);
            EditorUtility.SetDirty(buton);
            EditorSceneManager.MarkSceneDirty(scena);
            EditorSceneManager.SaveScene(scena);
            Selection.activeObject = panou.gameObject;
            EditorUtility.DisplayDialog("Unsteady",
                $"Gata, în scena {scena.name}: butonul „Istoric” în meniul de start și panoul istoricului. Scena e salvată.\n\n" +
                "Fișierul: Application.persistentDataPath/istoric.json (pe Quest: Android/data/com.unsteady.imr/files/istoric.json).", "OK");
        }

        // meniul de start are 700 px lățime (StartMenuBuilder); îl lățim ca butonul să nu atingă titlul
        const float LatimeMeniu = 860f;
        const float Margine = 22f;   // distanța butonului „Istoric” față de marginea de sus și cea din dreapta

        static PanouIstoric ConstruiestePanou()
        {
            var root = new GameObject("PanouIstoric", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            root.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 10f;
            root.AddComponent<TrackedDeviceGraphicRaycaster>();
            root.AddComponent<GraphicRaycaster>();
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(W, H);
            rt.localScale = Vector3.one * 0.001f;

            var bg = B.CreateImage("Fundal", rt, Bg);
            B.Stretch(bg.rectTransform);

            // de sus în jos: titlu, rezumatul testului, subtitlu, lista, butonul Înapoi (fără suprapuneri)
            var titlu = B.CreateText("Titlu", rt, "Istoric", 52, FontStyles.Bold,
                new Vector2(0, 250f), new Vector2(W - 60, 70));

            var test = B.CreateText("Rezumat_Test", rt, "", 26, FontStyles.Normal,
                new Vector2(0, 182f), new Vector2(W - 60, 64));
            test.enableAutoSizing = true; test.fontSizeMin = 16; test.fontSizeMax = 26;

            B.CreateText("Subtitlu_Lista", rt, "Ultimele 10 sesiuni", 22, FontStyles.Italic,
                new Vector2(0, 133f), new Vector2(W - 60, 30)).color = new Color(1, 1, 1, 0.6f);

            var lista = B.CreateText("Lista", rt, "", 22, FontStyles.Normal,
                new Vector2(0, -30f), new Vector2(W - 60, 290));   // de la +115 la -175
            lista.alignment = TextAlignmentOptions.TopLeft;
            lista.enableAutoSizing = true; lista.fontSizeMin = 12; lista.fontSizeMax = 22;

            var inapoi = B.CreateButton("Buton_Inapoi", rt, "Înapoi", new Vector2(0, -245f), new Vector2(280, 66), out _);

            var p = root.AddComponent<PanouIstoric>();
            p.titlu = titlu;
            p.rezumatTest = test;
            p.lista = lista;
            p.inapoi = inapoi;
            return p;
        }
    }
}
