using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Unsteady.Audio
{
    /// <summary>
    /// Dă sunet de click oricărui buton UI din joc, fără să trebuiască legat de mână fiecare.
    /// Pornește singur la încărcarea scenei (nu trebuie pus în scenă) și, o dată pe secundă,
    /// caută butoanele noi — inclusiv cele construite din cod (panouri, tabla) sau aflate pe obiecte ascunse.
    /// Fiecare buton primește ascultătorul o singură dată.
    /// </summary>
    public class SuneteButoane : MonoBehaviour
    {
        const float Interval = 1f;
        readonly HashSet<int> legate = new HashSet<int>();
        float urmator;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Porneste()
        {
            if (FindAnyObjectByType<SuneteButoane>() != null) return;
            var go = new GameObject("[Sunete butoane]");
            DontDestroyOnLoad(go);
            go.AddComponent<SuneteButoane>();
        }

        void Update()
        {
            if (Time.unscaledTime < urmator) return;
            urmator = Time.unscaledTime + Interval;
            Leaga();
        }

        void Leaga()
        {
            // FindObjectsOfTypeAll găsește și butoanele de pe obiecte inactive; prefaburile (fără scenă) le sărim
            foreach (var b in Resources.FindObjectsOfTypeAll<Button>())
            {
                if (b == null || !b.gameObject.scene.IsValid()) continue;
                if (!legate.Add(b.GetInstanceID())) continue;
                var t = b.transform;
                b.onClick.AddListener(() => { if (t != null) Sunete.Buton(t.position); });
            }
        }
    }
}
