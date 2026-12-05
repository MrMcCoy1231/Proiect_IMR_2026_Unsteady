using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Unsteady.UI
{
    /// <summary>
    /// Desenează linii frânte direct în UI (fără LineRenderer), ca să stea frumos pe un panou World Space.
    /// Punctele sunt în coordonatele zonei-sursă (ex: metri pe tablă); Zona spune ce dreptunghi din sursă
    /// se potrivește în acest RectTransform (păstrând proporțiile, centrat).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UILinii : MaskableGraphic
    {
        public float grosime = 3f;
        public Rect zona = new Rect(0, 0, 1, 1);
        readonly List<Vector2[]> linii = new List<Vector2[]>();

        public void Seteaza(IEnumerable<Vector2[]> trasee, Rect zonaSursa, float grosimeLinie)
        {
            linii.Clear();
            if (trasee != null)
                foreach (var t in trasee)
                    if (t != null && t.Length > 1) linii.Add(Rar(t, 600));
            zona = zonaSursa;
            grosime = grosimeLinie;
            SetVerticesDirty();
        }

        // Prea multe puncte într-o linie nu se văd oricum la mărimea asta: păstrăm cel mult max.
        static Vector2[] Rar(Vector2[] t, int max)
        {
            if (t.Length <= max) return t;
            var r = new Vector2[max];
            for (int i = 0; i < max; i++) r[i] = t[Mathf.RoundToInt((float)i / (max - 1) * (t.Length - 1))];
            return r;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (zona.width <= 0f || zona.height <= 0f) return;
            float s = Mathf.Min(r.width / zona.width, r.height / zona.height);
            Vector2 off = r.center - zona.center * s;
            float h = grosime * 0.5f;
            var c = (Color32)color;
            foreach (var l in linii)
            {
                for (int i = 0; i < l.Length - 1; i++)
                {
                    Vector2 a = l[i] * s + off, b = l[i + 1] * s + off;
                    Vector2 d = b - a;
                    if (d.sqrMagnitude < 1e-6f) continue;
                    Vector2 n = new Vector2(-d.y, d.x).normalized * h;
                    // prelungim puțin capetele, ca segmentele să se lege fără găuri
                    Vector2 e = d.normalized * h * 0.5f;
                    int k = vh.currentVertCount;
                    vh.AddVert(a - e + n, c, Vector2.zero);
                    vh.AddVert(a - e - n, c, Vector2.zero);
                    vh.AddVert(b + e - n, c, Vector2.zero);
                    vh.AddVert(b + e + n, c, Vector2.zero);
                    vh.AddTriangle(k, k + 1, k + 2);
                    vh.AddTriangle(k, k + 2, k + 3);
                }
            }
        }
    }
}
