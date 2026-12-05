using System;
using UnityEngine;

namespace Unsteady.Audio
{
    /// <summary>
    /// Un sunet continuu (buclă) atașat de un obiect: jetul de apă, markerul pe tablă, bzzz-ul sârmei.
    /// Setezi Volum (0..1) în fiecare frame; sunetul urcă / coboară lin și se oprește singur la 0.
    /// Dacă clipul lipsește din bibliotecă, nu face nimic.
    /// </summary>
    public class BuclaSunet : MonoBehaviour
    {
        /// <summary>Volumul dorit, 0..1.</summary>
        public float Volum { get; set; }
        /// <summary>Înălțimea sunetului (1 = normal).</summary>
        public float Pitch { get; set; } = 1f;
        [Tooltip("Cât de repede urmează volumul ținta (pe secundă).")]
        public float viteza = 8f;

        AudioSource sursa;
        Func<BibliotecaSunete, AudioClip> alegeClip;

        public static BuclaSunet Pe(GameObject go, Func<BibliotecaSunete, AudioClip> clip)
        {
            var b = go.AddComponent<BuclaSunet>();
            b.alegeClip = clip;
            return b;
        }

        void Start()
        {
            var bib = Sunete.Biblioteca;
            var clip = bib != null && alegeClip != null ? alegeClip(bib) : null;
            if (clip == null) { enabled = false; return; }
            sursa = gameObject.AddComponent<AudioSource>();
            Sunete.Configureaza3D(sursa);
            sursa.clip = clip;
            sursa.loop = true;
            sursa.volume = 0f;
        }

        void Update()
        {
            if (sursa == null) return;
            float tinta = Mathf.Clamp01(Volum) * (Sunete.Biblioteca != null ? Sunete.Biblioteca.volum : 1f);
            sursa.volume = Mathf.MoveTowards(sursa.volume, tinta, viteza * Time.deltaTime);
            sursa.pitch = Pitch;
            if (sursa.volume > 0.001f) { if (!sursa.isPlaying) sursa.Play(); }
            else if (sursa.isPlaying) sursa.Stop();
        }

        void OnDisable() { if (sursa != null) sursa.Stop(); }
    }
}
