using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Transformers;
using Unsteady.Audio;

namespace Unsteady.Joc
{
    /// <summary>Rezultatul jocului cu sârma.</summary>
    [Serializable]
    public struct RezultatSarma
    {
        public float timpSecunde;      // de la START la FINAL (sau până ai sărit)
        public int atingeri;           // de câte ori a atins inelul sârma
        public float timpInAtingere;   // secunde cu inelul pe sârmă
        public float progres;          // 0..1, cât din sârmă ai parcurs
        public bool terminat;          // ai ajuns la FINAL
    }

    /// <summary>
    /// Jocul cu sârma („nu atinge sârma”), pentru modul „Testează-ți mâna”.
    /// Totul se construiește din cod, în jurul acestui obiect: sârma îndoită (un tub pe o curbă Catmull-Rom),
    /// doi stâlpi (START turcoaz, FINAL coral) și bagheta cu inel, pe care o apuci cu grip.
    /// În fiecare frame verificăm 24 de puncte de pe inel: dacă vreunul e mai aproape de sârmă decât
    /// (raza tubului inelului + raza sârmei), e atingere → inel roșu, bzzz, vibrație.
    /// Cât timp ții bagheta, InelPeSarma ține inelul în jurul sârmei: dacă tragi mai tare, inelul se oprește
    /// în sârmă (atingere), nu iese de pe ea.
    /// Axele locale: x = de la START la FINAL (de la stânga la dreapta jucătorului), y = în sus, z = dinspre jucător spre masă.
    /// </summary>
    public class SarmaJoc : MonoBehaviour
    {
        [Header("Traseul (metri, în coordonatele locale)")]
        public Vector3[] puncteControl =
        {
            new Vector3(-0.26f, 0.00f, 0.00f),
            new Vector3(-0.16f, 0.06f, 0.03f),
            new Vector3(-0.06f, -0.02f, -0.04f),
            new Vector3(0.04f, 0.07f, 0.03f),
            new Vector3(0.14f, -0.01f, -0.03f),
            new Vector3(0.26f, 0.04f, 0.00f),
        };
        [Tooltip("Cât de sus stă sârma față de baza stâlpilor (m).")]
        public float inaltimeStalpi = 0.20f;

        [Header("Dimensiuni (m)")]
        public float razaSarma = 0.003f;
        [Tooltip("Raza inelului. Cu cât e mai mare față de sârmă, cu atât e mai ușor.")]
        public float razaInel = 0.024f;
        public float grosimeInel = 0.003f;
        public float lungimeBagheta = 0.22f;

        [Header("Culori")]
        public Color culoareSarma = new Color(0.72f, 0.74f, 0.78f);
        public Color culoareInel = new Color(0.92f, 0.92f, 0.90f);
        public Color culoareAtingere = new Color(0.95f, 0.30f, 0.25f);
        public Color culoareStart = new Color32(0x3A, 0xA6, 0xA0, 0xFF);
        public Color culoareFinal = new Color32(0xF2, 0x6D, 0x5B, 0xFF);

        public event Action<RezultatSarma> Gata;
        public bool Activ { get; private set; }
        public RezultatSarma Curent => rezultat;

        readonly List<Vector3> curba = new List<Vector3>();   // local
        readonly List<float> lungimi = new List<float>();     // lungimea cumulată
        float lungimeTotala;

        GameObject vizual;
        Transform bagheta, inel;
        XRGrabInteractable grab;
        Rigidbody rb;
        Renderer rendInel;
        Material matInel;
        BuclaSunet bzzz;
        Vector3 pozRepaus; Quaternion rotRepaus;
        float timpLasat;

        RezultatSarma rezultat;
        bool pornit, atinge, terminat;
        float tStart, ultimaAtingere = -10f, progresMax;
        readonly Vector3[] puncteInel = new Vector3[24];

        void Awake()
        {
            ConstruiesteCurba();
            Construieste();
            vizual.SetActive(false);
#if UNITY_EDITOR
            Unsteady.Dev.DevComenzi.Inregistreaza("sarma_test", () => { if (Activ) StartCoroutine(TestSarma()); });
            Unsteady.Dev.DevComenzi.Inregistreaza("sarma_constrangere", TestConstrangere);
            Unsteady.Dev.DevComenzi.Inregistreaza("sarma_apuca", () => StartCoroutine(TestApuca()));
#endif
        }

        // ---------------- API pentru flux ----------------

        public void Pregateste()
        {
            Activ = false;
            vizual.SetActive(true);
            AdaugaConstrangerea();
            rezultat = default;
            pornit = atinge = terminat = false;
            progresMax = 0f;
            PuneBaghetaInRepaus();
            SeteazaCuloareInel(culoareInel);
        }

        public void Porneste() { Activ = true; }

        public void Opreste()
        {
            Activ = false;
            if (bzzz != null) bzzz.Volum = 0f;
            if (grab != null && grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            vizual.SetActive(false);
        }

        // ---------------- joc ----------------

        void Update()
        {
            if (!vizual.activeSelf) return;
            bool tinut = grab != null && grab.isSelected;

            // lăsată din mână: după o secundă se întoarce la START
            if (!tinut && !terminat)
            {
                timpLasat += Time.deltaTime;
                if (timpLasat > 1f && (bagheta.position - transform.TransformPoint(pozRepaus)).sqrMagnitude > 1e-4f) PuneBaghetaInRepaus();
            }
            else timpLasat = 0f;

            if (!Activ || terminat) { if (bzzz != null) bzzz.Volum = 0f; return; }

            // unde e inelul pe sârmă
            Vector3 c = transform.InverseTransformPoint(inel.position);
            float t = CelMaiApropiat(c, out Vector3 pc);
            bool peSarma = (c - pc).magnitude < razaInel;                 // sârma trece prin inel
            bool contact = !peSarma || ContactInel();

            if (tinut && !pornit && t > 0.02f && t < 0.2f && peSarma)
            {
                pornit = true;
                tStart = Time.time;
            }
            if (pornit)
            {
                if (peSarma) progresMax = Mathf.Max(progresMax, t);
                rezultat.timpSecunde = Time.time - tStart;
                rezultat.progres = progresMax;

                if (contact && tinut)
                {
                    rezultat.timpInAtingere += Time.deltaTime;
                    if (!atinge && Time.time - ultimaAtingere > 0.15f)
                    {
                        rezultat.atingeri++;
                        Vibreaza(0.6f, 0.08f);
                    }
                    ultimaAtingere = Time.time;
                }
                atinge = contact && tinut;
                SeteazaCuloareInel(atinge ? culoareAtingere : culoareInel);
                if (bzzz != null) bzzz.Volum = atinge ? 1f : 0f;
                if (atinge) Vibreaza(0.35f, 0.05f);

                if (progresMax >= 0.97f)
                {
                    terminat = true;
                    rezultat.terminat = true;
                    rezultat.progres = 1f;
                    SeteazaCuloareInel(culoareStart);
                    if (bzzz != null) bzzz.Volum = 0f;
                    Sunete.Ding(inel.position);
                    Activ = false;
                    Gata?.Invoke(rezultat);
                }
            }
        }

        /// <summary>Oprește proba înainte de final (butonul „Sari peste”): întoarce ce s-a făcut până acum.</summary>
        public RezultatSarma Termina()
        {
            Activ = false;
            if (bzzz != null) bzzz.Volum = 0f;
            if (pornit) rezultat.timpSecunde = Time.time - tStart;
            rezultat.progres = progresMax;
            return rezultat;
        }

        bool ContactInel()
        {
            // 24 de puncte pe cercul inelului, în coordonatele locale ale jocului
            Vector3 centru = inel.position, ax1 = inel.right, ax2 = inel.up;   // inelul e în planul (right, up) al lui
            float prag = grosimeInel + razaSarma + 0.0008f;   // puțin peste, ca inelul oprit fix în sârmă să conteze ca atingere
            for (int i = 0; i < puncteInel.Length; i++)
            {
                float a = i * Mathf.PI * 2f / puncteInel.Length;
                Vector3 p = centru + (ax1 * Mathf.Cos(a) + ax2 * Mathf.Sin(a)) * razaInel;
                Vector3 pl = transform.InverseTransformPoint(p);
                CelMaiApropiat(pl, out Vector3 q);
                if ((pl - q).sqrMagnitude < prag * prag) return true;
            }
            return false;
        }

        void Vibreaza(float amp, float durata)
        {
            if (grab == null || !grab.isSelected) return;
            var interactor = grab.firstInteractorSelecting;
            if (interactor == null) return;
            var h = interactor.handedness;
            if (h == InteractorHandedness.Left) HapticsUtility.SendHapticImpulse(amp, durata, HapticsUtility.Controller.Left);
            else if (h == InteractorHandedness.Right) HapticsUtility.SendHapticImpulse(amp, durata, HapticsUtility.Controller.Right);
        }

        // ---------------- geometria ----------------

        void ConstruiesteCurba()
        {
            curba.Clear(); lungimi.Clear();
            var p = puncteControl;
            int segPe = 40;
            for (int i = 0; i < p.Length - 1; i++)
            {
                Vector3 p0 = p[Mathf.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(p.Length - 1, i + 2)];
                for (int k = 0; k < segPe; k++) curba.Add(CatmullRom(p0, p1, p2, p3, k / (float)segPe));
            }
            curba.Add(p[p.Length - 1]);
            lungimeTotala = 0f; lungimi.Add(0f);
            for (int i = 1; i < curba.Count; i++) { lungimeTotala += (curba[i] - curba[i - 1]).magnitude; lungimi.Add(lungimeTotala); }
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        /// <summary>Cel mai apropiat punct de pe sârmă (local) și poziția lui de-a lungul ei, 0..1.</summary>
        float CelMaiApropiat(Vector3 x, out Vector3 punct)
        {
            float best = float.MaxValue; punct = curba[0]; float bestL = 0f;
            for (int i = 0; i < curba.Count - 1; i++)
            {
                Vector3 a = curba[i], b = curba[i + 1], ab = b - a;
                float u = Mathf.Clamp01(Vector3.Dot(x - a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude));
                Vector3 q = a + ab * u;
                float d = (x - q).sqrMagnitude;
                if (d < best) { best = d; punct = q; bestL = lungimi[i] + ab.magnitude * u; }
            }
            return lungimeTotala > 0f ? bestL / lungimeTotala : 0f;
        }

        Vector3 TangentaLa(int i)
        {
            Vector3 a = curba[Mathf.Max(0, i - 1)], b = curba[Mathf.Min(curba.Count - 1, i + 1)];
            return (b - a).normalized;
        }

        void Construieste()
        {
            vizual = new GameObject("Vizual");
            vizual.transform.SetParent(transform, false);

            // sârma
            var sarma = new GameObject("Sarma", typeof(MeshFilter), typeof(MeshRenderer));
            sarma.transform.SetParent(vizual.transform, false);
            sarma.GetComponent<MeshFilter>().sharedMesh = Tub(curba, razaSarma, 8);
            sarma.GetComponent<MeshRenderer>().sharedMaterial = Mat(culoareSarma, 0.8f, 0.6f);

            // stâlpii (de la capetele sârmei în jos) + plăcuțele START / FINAL
            Stalp("Stalp_Start", curba[0], culoareStart, "START");
            Stalp("Stalp_Final", curba[curba.Count - 1], culoareFinal, "FINAL");

            // bagheta: mâner + inel
            var b = new GameObject("Bagheta");
            b.transform.SetParent(vizual.transform, false);
            bagheta = b.transform;
            var maner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            maner.name = "Maner";
            maner.transform.SetParent(bagheta, false);
            maner.transform.localScale = new Vector3(0.022f, lungimeBagheta * 0.5f, 0.022f);
            maner.transform.localPosition = new Vector3(0f, -lungimeBagheta * 0.5f - razaInel, 0f);
            maner.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.20f, 0.22f, 0.26f), 0f, 0.4f);
            var tija = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tija.name = "Tija";
            DestroyImmediate(tija.GetComponent<Collider>());
            tija.transform.SetParent(bagheta, false);
            tija.transform.localScale = new Vector3(0.005f, razaInel * 0.5f, 0.005f);
            tija.transform.localPosition = new Vector3(0f, -razaInel * 0.5f - 0.001f, 0f);
            tija.GetComponent<Renderer>().sharedMaterial = Mat(culoareSarma, 0.8f, 0.6f);

            var inelGo = new GameObject("Inel", typeof(MeshFilter), typeof(MeshRenderer));
            inelGo.transform.SetParent(bagheta, false);
            inelGo.transform.localPosition = new Vector3(0f, razaInel, 0f);   // centrul inelului, deasupra tijei
            inel = inelGo.transform;
            inelGo.GetComponent<MeshFilter>().sharedMesh = Tor(razaInel, grosimeInel, 32, 8);
            rendInel = inelGo.GetComponent<MeshRenderer>();
            matInel = Mat(culoareInel, 0.6f, 0.6f);
            rendInel.sharedMaterial = matInel;

            rb = b.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            grab = b.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.smoothPosition = false; grab.smoothRotation = false;

            bzzz = BuclaSunet.Pe(inelGo, s => s.bzzzBucla);

            // repaus: inelul în jurul sârmei, puțin după START, cu mânerul în jos
            int i0 = Mathf.Max(1, curba.Count / 25);
            Vector3 tan = TangentaLa(i0);
            rotRepaus = Quaternion.LookRotation(tan, Vector3.up);   // inelul e în planul (right, up) → perpendicular pe sârmă
            pozRepaus = curba[i0] - rotRepaus * new Vector3(0f, razaInel, 0f);
            PuneBaghetaInRepaus();
        }

        bool constrangereAdaugata;

        // Transformerul obișnuit (pune bagheta în mână), apoi InelPeSarma (o ține pe sârmă), în ordinea asta.
        // Se adaugă după ce obiectul e activ, ca XRGrabInteractable să fi trecut prin Awake.
        void AdaugaConstrangerea()
        {
            if (constrangereAdaugata || grab == null) return;
            var general = bagheta.gameObject.AddComponent<XRGeneralGrabTransformer>();
            var inelPeSarma = bagheta.gameObject.AddComponent<InelPeSarma>();
            inelPeSarma.joc = this;
            grab.AddSingleGrabTransformer(general);
            grab.AddSingleGrabTransformer(inelPeSarma);
            constrangereAdaugata = true;
        }

        /// <summary>Cel mai apropiat punct de pe sârmă de un punct din lume, și direcția sârmei acolo (în lume).</summary>
        public void CelMaiApropiatLume(Vector3 punctLume, out Vector3 qLume, out Vector3 tangentaLume)
        {
            Vector3 x = transform.InverseTransformPoint(punctLume);
            float t = CelMaiApropiat(x, out Vector3 q);
            qLume = transform.TransformPoint(q);
            tangentaLume = transform.TransformDirection(TangentaLaLungime(t)).normalized;
        }

        Vector3 TangentaLaLungime(float t)
        {
            float l = t * lungimeTotala;
            int i = 1;
            while (i < lungimi.Count - 1 && lungimi[i] < l) i++;
            return (curba[i] - curba[i - 1]).normalized;
        }

        void PuneBaghetaInRepaus()
        {
            if (bagheta == null) return;
            if (grab != null && grab.isSelected) return;
            bagheta.localPosition = pozRepaus;
            bagheta.localRotation = rotRepaus;
            if (rb != null) { rb.isKinematic = true; }
            timpLasat = 0f;
        }

        void Stalp(string nume, Vector3 varf, Color culoare, string eticheta)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            s.name = nume;
            DestroyImmediate(s.GetComponent<Collider>());
            s.transform.SetParent(vizual.transform, false);
            float h = inaltimeStalpi + varf.y;
            s.transform.localScale = new Vector3(0.008f, h * 0.5f, 0.008f);
            s.transform.localPosition = new Vector3(varf.x, varf.y - h * 0.5f, varf.z);
            s.GetComponent<Renderer>().sharedMaterial = Mat(culoareSarma, 0.8f, 0.6f);

            var baza = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baza.name = nume + "_Baza";
            DestroyImmediate(baza.GetComponent<Collider>());
            baza.transform.SetParent(vizual.transform, false);
            baza.transform.localScale = new Vector3(0.07f, 0.006f, 0.07f);
            baza.transform.localPosition = new Vector3(varf.x, -inaltimeStalpi + 0.006f, varf.z);
            baza.GetComponent<Renderer>().sharedMaterial = Mat(culoare, 0f, 0.5f);

            var t = new GameObject(nume + "_Text");
            t.transform.SetParent(vizual.transform, false);
            t.transform.localPosition = varf + new Vector3(0f, 0.045f, 0f);
            t.transform.localRotation = Quaternion.identity;   // jucătorul stă pe partea -z și se uită spre +z
            var tmp = t.AddComponent<TMPro.TextMeshPro>();
            tmp.text = eticheta; tmp.fontSize = 0.25f; tmp.fontStyle = TMPro.FontStyles.Bold;
            tmp.alignment = TMPro.TextAlignmentOptions.Center; tmp.color = culoare;
            tmp.rectTransform.sizeDelta = new Vector2(0.2f, 0.05f);
        }

        void SeteazaCuloareInel(Color c)
        {
            if (matInel == null) return;
            matInel.SetColor("_BaseColor", c);
            matInel.color = c;
        }

        static Material Mat(Color c, float metalic, float neted)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(sh != null ? sh : Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.color = c;
            m.SetFloat("_Metallic", metalic); m.SetFloat("_Smoothness", neted);
            return m;
        }

        // Tub de-a lungul unei curbe (cadre transportate paralel, ca tubul să nu se răsucească).
        static Mesh Tub(List<Vector3> c, float r, int laturi)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tr = new List<int>();
            Vector3 tPrev = (c[1] - c[0]).normalized;
            Vector3 normal = Vector3.Cross(tPrev, Vector3.up).sqrMagnitude > 1e-4f ? Vector3.Cross(tPrev, Vector3.up).normalized : Vector3.right;
            for (int i = 0; i < c.Count; i++)
            {
                Vector3 t = (c[Mathf.Min(c.Count - 1, i + 1)] - c[Mathf.Max(0, i - 1)]).normalized;
                normal = Vector3.ProjectOnPlane(normal, t).normalized;
                Vector3 bin = Vector3.Cross(t, normal);
                for (int k = 0; k < laturi; k++)
                {
                    float a = k * Mathf.PI * 2f / laturi;
                    Vector3 d = normal * Mathf.Cos(a) + bin * Mathf.Sin(a);
                    v.Add(c[i] + d * r); n.Add(d);
                }
                if (i > 0)
                    for (int k = 0; k < laturi; k++)
                    {
                        int a0 = (i - 1) * laturi + k, a1 = (i - 1) * laturi + (k + 1) % laturi;
                        int b0 = i * laturi + k, b1 = i * laturi + (k + 1) % laturi;
                        tr.Add(a0); tr.Add(b0); tr.Add(a1);
                        tr.Add(a1); tr.Add(b0); tr.Add(b1);
                    }
            }
            var m = new Mesh { name = "Sarma" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tr, 0); m.RecalculateBounds();
            return m;
        }

        // Tor în planul XY (normala pe Z).
        static Mesh Tor(float R, float r, int seg, int laturi)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tr = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector3 c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int k = 0; k <= laturi; k++)
                {
                    float b = k * Mathf.PI * 2f / laturi;
                    Vector3 d = c * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v.Add(c * R + d * r); n.Add(d);
                }
            }
            int L = laturi + 1;
            for (int i = 0; i < seg; i++)
                for (int k = 0; k < laturi; k++)
                {
                    int a0 = i * L + k, a1 = i * L + k + 1, b0 = (i + 1) * L + k, b1 = (i + 1) * L + k + 1;
                    tr.Add(a0); tr.Add(b0); tr.Add(a1);
                    tr.Add(a1); tr.Add(b0); tr.Add(b1);
                }
            var m = new Mesh { name = "Inel" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tr, 0); m.RecalculateBounds();
            return m;
        }

        // ---------------- test în Editor ----------------

        // Trage „mâna” departe de sârmă în 200 de poziții la întâmplare și verifică unde ajunge inelul după InelPeSarma.
        void TestConstrangere()
        {
            if (vizual == null) return;
            bool era = vizual.activeSelf;
            vizual.SetActive(true);
            AdaugaConstrangerea();
            var tr = bagheta.GetComponent<InelPeSarma>();
            float maxim = razaInel - grosimeInel - razaSarma, celMaiDeparte = 0f, unghiMaxim = 0f;
            int laLimita = 0;
            var rnd = new System.Random(1);
            for (int k = 0; k < 200; k++)
            {
                Vector3 pe = transform.TransformPoint(curba[rnd.Next(curba.Count)]);
                Vector3 mana = pe + new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * 0.3f;
                var pose = new Pose(mana, Quaternion.Euler(rnd.Next(360), rnd.Next(360), rnd.Next(360)));
                Vector3 sc = Vector3.one;
                tr.Process(grab, XRInteractionUpdateOrder.UpdatePhase.Dynamic, ref pose, ref sc);
                if (tr.LaLimita) laLimita++;
                Vector3 c = pose.position + pose.rotation * new Vector3(0f, razaInel, 0f);
                CelMaiApropiatLume(c, out Vector3 q, out Vector3 tg);
                celMaiDeparte = Mathf.Max(celMaiDeparte, (c - q).magnitude);
                float ang = Vector3.Angle(pose.rotation * Vector3.forward, tg);
                unghiMaxim = Mathf.Max(unghiMaxim, ang > 90f ? 180f - ang : ang);
            }
            vizual.SetActive(era);
            Debug.Log($"[Sarma] Constrângere: 200 de poziții, {laLimita} trase până în sârmă; centrul inelului a ajuns cel mult la " +
                      $"{celMaiDeparte * 1000f:0.0} mm de sârmă (limita {maxim * 1000f:0.0} mm); înclinare maximă față de sârmă {unghiMaxim:0}°.");
        }

        // Apucă bagheta cu mâna dreaptă (prin cod, de la distanță) și vezi dacă inelul rămâne pe sârmă.
        System.Collections.IEnumerator TestApuca()
        {
            if (!vizual.activeSelf) Pregateste();
            var im = grab.interactionManager != null ? grab.interactionManager : FindAnyObjectByType<XRInteractionManager>();
            NearFarInteractor nf = null;
            foreach (var x in FindObjectsByType<NearFarInteractor>())
                if (x.handedness == InteractorHandedness.Right && x.isActiveAndEnabled) { nf = x; break; }
            if (im == null || nf == null) { Debug.LogWarning("[Sarma] Nu găsesc managerul sau interactorul din dreapta."); yield break; }
            im.SelectEnter((IXRSelectInteractor)nf, (IXRSelectInteractable)grab);
            float maxD = 0f; int cadre = 0;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                yield return null;
                CelMaiApropiatLume(inel.position, out Vector3 q, out _);
                maxD = Mathf.Max(maxD, (inel.position - q).magnitude); cadre++;
            }
            bool tinut = grab.isSelected;
            float departe = (nf.transform.position - inel.position).magnitude;
            im.SelectExit((IXRSelectInteractor)nf, (IXRSelectInteractable)grab);
            Debug.Log($"[Sarma] Apucată prin cod: ținută={tinut}, {cadre} cadre, controllerul la {departe * 100f:0} cm de inel; " +
                      $"centrul inelului cel mult la {maxD * 1000f:0.0} mm de sârmă (limita {(razaInel - grosimeInel - razaSarma) * 1000f:0.0} mm).");
        }

        System.Collections.IEnumerator TestSarma()
        {
            // mută bagheta singură de-a lungul sârmei, cu un tremur mic, ca și cum ar ține-o cineva
            bool kin = rb.isKinematic; rb.isKinematic = true;
            pornit = true; tStart = Time.time;
            float durata = 6f;
            for (float t = 0f; t < durata && Activ; t += Time.deltaTime)
            {
                float u = Mathf.Lerp(0.03f, 1f, t / durata);
                int i = Mathf.Clamp(Mathf.RoundToInt(u * (curba.Count - 1)), 1, curba.Count - 1);
                Quaternion rot = Quaternion.LookRotation(TangentaLa(i), Vector3.up);
                Vector3 tremur = new Vector3(0f, Mathf.Sin(t * 33f), Mathf.Cos(t * 27f)) * razaInel * 0.75f;
                bagheta.localRotation = rot;
                bagheta.localPosition = curba[i] + tremur - rot * new Vector3(0f, razaInel, 0f);
                // simulăm că e ținută: fără grab, Update nu numără atingerile, așa că le numărăm aici
                Vector3 c = transform.InverseTransformPoint(inel.position);
                float tt = CelMaiApropiat(c, out Vector3 pc);
                progresMax = Mathf.Max(progresMax, tt);
                bool contact = ContactInel();
                if (contact) { rezultat.timpInAtingere += Time.deltaTime; if (!atinge) rezultat.atingeri++; }
                atinge = contact;
                SeteazaCuloareInel(atinge ? culoareAtingere : culoareInel);
                yield return null;
            }
            rb.isKinematic = kin;
            rezultat.timpSecunde = Time.time - tStart; rezultat.progres = 1f; rezultat.terminat = true;
            terminat = true; Activ = false;
            Gata?.Invoke(rezultat);
        }
    }
}
