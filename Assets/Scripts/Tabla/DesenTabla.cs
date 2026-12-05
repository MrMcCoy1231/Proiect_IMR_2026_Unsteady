using System.Collections.Generic;
using UnityEngine;

namespace Unsteady.Tabla
{
    /// <summary>
    /// Ce a desenat utilizatorul pe tablă la o încercare, în coordonatele tablei (metri, centrul tablei = 0,0;
    /// x spre dreapta, y în sus). Îl folosesc miniaturile de pe ecranul de rezultate.
    /// </summary>
    public class DesenTabla
    {
        public readonly List<Vector2[]> cuvant = new List<Vector2[]>();
        public readonly List<Vector2[]> spirala = new List<Vector2[]>();
        public string textCuvant;

        // ghidajele
        public float yRand, inaltimeRand, jumLatime, jumInaltime;
        public Vector2 centruSpirala;
        public float spiralaA, spiralaB, spiralaTure;

        // măsurători
        public float abatereRandCm;
        public int iesiriRand;
        public float abatereSpiralaMm;
        public float acoperireSpirala;   // 0..1
        public bool areSpirala;

        public float RazaMaxSpirala => spiralaA + spiralaB * spiralaTure * 2f * Mathf.PI;

        /// <summary>Punctele spiralei ideale (ghidajul).</summary>
        public List<Vector2> GhidajSpirala(int puncte = 240)
        {
            var l = new List<Vector2>(puncte + 1);
            float max = spiralaTure * 2f * Mathf.PI;
            for (int i = 0; i <= puncte; i++)
            {
                float th = max * i / puncte;
                float r = spiralaA + spiralaB * th;
                l.Add(centruSpirala + new Vector2(Mathf.Cos(th), Mathf.Sin(th)) * r);
            }
            return l;
        }
    }

    /// <summary>
    /// Măsoară cât de bine urmărește un traseu spirala Arhimede r = a + b·θ.
    /// Pentru fiecare punct: unghiul față de centru, tura cea mai apropiată, abaterea |r − r_ideal|.
    /// Acoperirea = câte din cele N bucăți ale spiralei au fost atinse (la mai puțin de toleranta).
    /// </summary>
    public class MasuraSpirala
    {
        readonly Vector2 centru; readonly float a, b, ture, toleranta;
        readonly bool[] bucati;
        float suma; int n;

        public MasuraSpirala(Vector2 centru, float a, float b, float ture, float toleranta = 0.02f, int nrBucati = 72)
        {
            this.centru = centru; this.a = a; this.b = b; this.ture = ture; this.toleranta = toleranta;
            bucati = new bool[nrBucati];
        }

        public int Puncte => n;
        public float AbatereMedie => n > 0 ? suma / n : 0f;   // metri
        public float Acoperire
        {
            get { int k = 0; foreach (var x in bucati) if (x) k++; return (float)k / bucati.Length; }
        }

        /// <summary>Adaugă un punct; întoarce abaterea lui (metri).</summary>
        public float Adauga(Vector2 p)
        {
            Vector2 d = p - centru;
            float r = d.magnitude;
            float th0 = Mathf.Atan2(d.y, d.x); if (th0 < 0) th0 += 2f * Mathf.PI;
            float max = ture * 2f * Mathf.PI;
            float best = float.MaxValue, bestTh = 0f;
            for (int k = 0; k <= Mathf.CeilToInt(ture); k++)
            {
                float th = th0 + 2f * Mathf.PI * k;
                if (th > max + 0.5f) break;
                float dev = Mathf.Abs(r - (a + b * Mathf.Min(th, max)));
                if (dev < best) { best = dev; bestTh = th; }
            }
            // în centru (r < a) orice unghi e aproape bun
            if (r < a) { best = a - r; bestTh = 0f; }
            suma += best; n++;
            if (best < toleranta)
            {
                int i = Mathf.Clamp(Mathf.FloorToInt(bestTh / max * bucati.Length), 0, bucati.Length - 1);
                bucati[i] = true;
            }
            return best;
        }
    }
}
