using System.Collections.Generic;
using UnityEngine;

namespace Unsteady.Audio
{
    /// <summary>
    /// Punctul unic prin care tot proiectul redă sunete. Se apelează de oriunde, fără nimic pus în scenă:
    ///   Sunete.Tasta(pozitie, corect)    Sunete.Buton(pozitie)    Sunete.Ding(pozitie)    Sunete.Stropi(pozitie, 0..1)
    /// Pentru sunetele continue (apă, marker, bzzz) se folosește BuclaSunet:
    ///   var b = BuclaSunet.Pe(gameObject, b => b.apaBucla);   apoi, în fiecare frame:   b.Volum = 0..1;
    /// Clipurile vin din BibliotecaSunete (Resources/Sunete). Dacă un clip lipsește, apelul nu face nimic.
    /// </summary>
    public static class Sunete
    {
        static BibliotecaSunete biblioteca;
        static bool incarcat;
        static readonly List<AudioSource> pool = new List<AudioSource>();
        static int urmatorul;
        const int MarimePool = 10;

        public static BibliotecaSunete Biblioteca
        {
            get
            {
                if (!incarcat) { biblioteca = Resources.Load<BibliotecaSunete>("Sunete/BibliotecaSunete"); incarcat = true; }
                return biblioteca;
            }
        }

        public static void Tasta(Vector3 p, bool corect = true)
        {
            var b = Biblioteca; if (b == null) return;
            if (!corect && b.tastaGresita != null) Unic(b.tastaGresita, p, 0.9f);
            else Unic(b.tasta, p, 0.8f, corect ? Random.Range(0.96f, 1.04f) : 0.8f);
        }

        public static void Buton(Vector3 p) { var b = Biblioteca; if (b != null) Unic(b.buton, p, 0.7f); }

        public static void Ding(Vector3 p) { var b = Biblioteca; if (b != null) Unic(b.ding, p, 0.9f); }

        /// <param name="intensitate">0..1: cât de tare (debit, înălțimea de la care cade apa).</param>
        /// <param name="ton">1 = normal; sub 1 = mai grav (ex. apă care cade de sus pe podea).</param>
        public static void Stropi(Vector3 p, float intensitate = 1f, float ton = 1f)
        {
            var b = Biblioteca;
            if (b == null || b.stropi == null || b.stropi.Length == 0) return;
            Unic(b.stropi[Random.Range(0, b.stropi.Length)], p, Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(intensitate)), ton * Random.Range(0.9f, 1.1f));
        }

        /// <summary>Redă un clip o singură dată, în punctul dat (sunet 3D).</summary>
        public static void Unic(AudioClip clip, Vector3 p, float volum = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            var s = Sursa();
            if (s == null) return;
            s.transform.position = p;
            s.pitch = pitch;
            s.PlayOneShot(clip, volum * (Biblioteca != null ? Biblioteca.volum : 1f));
        }

        static AudioSource Sursa()
        {
            pool.RemoveAll(x => x == null);
            if (pool.Count < MarimePool)
            {
                var go = new GameObject("Sunet");
                Object.DontDestroyOnLoad(go);
                var s = go.AddComponent<AudioSource>();
                Configureaza3D(s);
                pool.Add(s);
                return s;
            }
            urmatorul = (urmatorul + 1) % pool.Count;
            return pool[urmatorul];
        }

        public static void Configureaza3D(AudioSource s)
        {
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = 0.4f;
            s.maxDistance = 12f;
            s.dopplerLevel = 0f;
        }
    }
}
