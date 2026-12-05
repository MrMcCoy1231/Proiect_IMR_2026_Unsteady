#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Unsteady.Dev
{
    /// <summary>
    /// Doar în Editor, în Play: comenzi de test pornite dintr-un fișier, fără tastatură.
    /// Scrii numele comenzii în Temp/unsteady_cmd.txt (ex: "tremor_obiect") și scriptul o rulează
    /// în maxim o jumătate de secundă, apoi golește fișierul. Rezultatele apar în consolă.
    /// </summary>
    public class DevComenzi : MonoBehaviour
    {
        static readonly Dictionary<string, Action> comenzi = new Dictionary<string, Action>();
        static DevComenzi instanta;
        float timer;

        public static void Inregistreaza(string nume, Action a)
        {
            Asigura();
            comenzi[nume] = a;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Asigura()
        {
            if (instanta != null) return;
            var go = new GameObject("[Dev] Comenzi");
            go.hideFlags = HideFlags.DontSave;
            DontDestroyOnLoad(go);
            instanta = go.AddComponent<DevComenzi>();
        }

        static string Fisier => Path.Combine(Application.dataPath, "..", "Temp", "unsteady_cmd.txt");

        void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.5f;
            string f = Fisier;
            if (!File.Exists(f)) return;
            string text;
            try { text = File.ReadAllText(f).Trim(); File.WriteAllText(f, ""); }
            catch { return; }
            if (string.IsNullOrEmpty(text)) return;
            foreach (var linie in text.Split('\n'))
            {
                string c = linie.Trim();
                if (c.Length == 0) continue;
                if (comenzi.TryGetValue(c, out var a))
                {
                    Debug.Log($"[Dev] Rulez comanda: {c}");
                    try { a(); } catch (Exception e) { Debug.LogException(e); }
                }
                else Debug.LogWarning($"[Dev] Comandă necunoscută: {c}. Știu: {string.Join(", ", comenzi.Keys)}");
            }
        }
    }
}
#endif
