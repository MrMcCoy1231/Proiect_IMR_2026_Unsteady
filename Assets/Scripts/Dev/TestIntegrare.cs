#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Unsteady.Dev
{
    /// <summary>
    /// Doar în Editor, în Play. Comenzi (prin Temp/unsteady_cmd.txt):
    ///   sunete_log   – 20 s, scrie în consolă ce sunete pornesc (clipul și volumul), ca să verifici fără căști;
    ///   istoric_log  – unde e fișierul de istoric și ultimele sesiuni salvate;
    ///   istoric_arata – deschide panoul „Istoric”, ca din butonul din meniu.
    /// </summary>
    public class TestIntegrare : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Creeaza()
        {
            var go = new GameObject("[Dev] Test integrare");
            go.hideFlags = HideFlags.DontSave;
            DontDestroyOnLoad(go);
            var t = go.AddComponent<TestIntegrare>();
            DevComenzi.Inregistreaza("sunete_log", () => t.StartCoroutine(t.LogSunete()));
            DevComenzi.Inregistreaza("istoric_log", LogIstoric);
            DevComenzi.Inregistreaza("istoric_arata", () =>
            {
                var p = FindAnyObjectByType<Unsteady.UI.PanouIstoric>(FindObjectsInactive.Include);
                if (p == null) Debug.LogWarning("[TestIntegrare] Nu există PanouIstoric în scenă.");
                else p.Arata();
            });
        }

        IEnumerator LogSunete()
        {
            var vazute = new HashSet<string>();
            Debug.Log("[TestIntegrare] Ascult sunetele 20 s...");
            for (float t = 0; t < 20f; t += 0.1f)
            {
                foreach (var s in FindObjectsByType<AudioSource>())
                {
                    if (s == null || !s.isPlaying) continue;
                    string clip = s.clip != null ? s.clip.name : "(PlayOneShot)";
                    string cheie = s.gameObject.name + "/" + clip;
                    if (vazute.Add(cheie))
                        Debug.Log($"[TestIntegrare] Sunet: {s.gameObject.name} · {clip} · volum {s.volume:0.00} · pitch {s.pitch:0.00}");
                }
                yield return new WaitForSeconds(0.1f);
            }
            Debug.Log($"[TestIntegrare] Gata: {vazute.Count} surse de sunet diferite au pornit.");
        }

        static void LogIstoric()
        {
            var toate = Unsteady.Date.Istoric.Toate;
            Debug.Log($"[TestIntegrare] Istoric: {toate.Count} sesiuni în {Unsteady.Date.Istoric.Cale}");
            foreach (var s in toate.Reverse().Take(5))
                Debug.Log($"[TestIntegrare]   {s.data} · {s.mod} · " +
                          (s.EsteTest ? $"scor {s.scorStabilitate}/100" : $"{s.incercari.Count} încercări, nivel {s.nivel}"));
        }
    }
}
#endif
