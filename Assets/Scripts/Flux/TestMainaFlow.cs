using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Unsteady.Joc;
using Unsteady.Tabla;
using Unsteady.Tremor;
using Unsteady.UI;

namespace Unsteady.Flux
{
    /// <summary>Rezultatul unei sesiuni „Testează-ți mâna”. Ștefan îl poate salva în istoric (evenimentul SesiuneTerminata).</summary>
    [Serializable]
    public struct RezultatTestMana
    {
        public DateTime data;
        public int scor;                 // 0..100
        public float scorSpirala;        // 0..1
        public float scorSarma;          // 0..1
        public float abatereSpiralaMm;
        public float acoperireSpirala;   // 0..1
        public RezultatSarma sarma;
        public bool spiralaSarita, sarmaSarita;
    }

    /// <summary>
    /// Modul „Testează-ți mâna”: două probe cu mâna ta reală, fără tremor artificial.
    ///   Intro → Proba 1: spirala pe tablă → Proba 2: jocul cu sârma → Scor de stabilitate (0–100) → meniu.
    /// Folosește același panou ca modul Empatie (PanouFlux). Nu e un test medical, doar un scor de joc.
    /// </summary>
    public class TestMainaFlow : MonoBehaviour
    {
        public static TestMainaFlow Instance { get; private set; }
        /// <summary>Trimis la finalul fiecărei sesiuni (pentru istoric).</summary>
        public static event Action<RezultatTestMana> SesiuneTerminata;

        [Header("Legături (completate de Unsteady → 14)")]
        public PanouFlux panou;
        public StartMenu meniu;
        public TablaScris tabla;
        public SarmaJoc sarma;

        [Header("Scor (praguri reglabile după teste)")]
        [Tooltip("La abaterea asta (mm) scorul spiralei ajunge la 0.")]
        public float abatereMaximaMm = 20f;
        [Tooltip("La atâtea atingeri scorul sârmei ajunge la 0.")]
        public int atingeriMaxime = 15;
        [Tooltip("La atâtea secunde cu inelul pe sârmă scorul sârmei ajunge la 0.")]
        public float timpAtingereMaxim = 10f;

        public bool Activ { get; private set; }

        RezultatTestMana rez;
        bool shortcutInitial;
        // ce probă așteaptă un rezultat; așa „Sari peste” apăsat în pauza de după o probă nu o mai termină a doua oară
        bool astepSpirala, astepSarma;
        TremorManager TM => TremorManager.Instance;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
#if UNITY_EDITOR
            Unsteady.Dev.DevComenzi.Inregistreaza("test_start", Incepe);
            Unsteady.Dev.DevComenzi.Inregistreaza("test_next", () => { if (Activ && panou != null) panou.ApasaButonulPrincipal(); });
#endif
        }

        // ---------------- pornire / oprire ----------------

        public void Incepe()
        {
            if (Activ || panou == null) return;
            if (EmpatieFlow.Instance != null && EmpatieFlow.Instance.Activ) return;
            Activ = true;
            if (meniu != null) meniu.gameObject.SetActive(false);
            if (TM != null) { shortcutInitial = TM.controllerShortcut; TM.controllerShortcut = false; TM.SetLevel(TremorLevel.Oprit); }
            // stațiile modului Empatie stau ascunse
            foreach (var s in FindObjectsByType<MonoBehaviour>().OfType<IStatie>()) s.Opreste();
            rez = new RezultatTestMana { data = DateTime.Now };

            panou.ArataCard("Testează-ți mâna",
                "Două probe scurte, cu mâna ta, <b>fără tremor artificial</b>:\n" +
                "1. trasezi o <b>spirală</b> pe tablă;\n2. treci un <b>inel</b> de-a lungul unei sârme, fără s-o atingi.\n" +
                "La final primești un scor de stabilitate de la 0 la 100.",
                "Scor de joc pentru precizia mâinii. Nu înlocuiește un consult medical.",
                ArataProbaSpirala);
        }

        public void Termina()
        {
            astepSpirala = astepSarma = false;
            if (tabla != null) { tabla.Gata -= LaSpirala; tabla.DoarSpirala = false; tabla.Opreste(); }
            if (sarma != null) { sarma.Gata -= LaSarma; sarma.Opreste(); }
            if (panou != null) { panou.AscundeDesene(); panou.Ascunde(); }
            if (TM != null) { TM.SetLevel(TremorLevel.Oprit); TM.controllerShortcut = shortcutInitial; }
            Activ = false;
            if (meniu != null) meniu.ShowMenu();
        }

        // ---------------- proba 1: spirala ----------------

        void ArataProbaSpirala()
        {
            if (tabla == null) { rez.spiralaSarita = true; ArataProbaSarma(); return; }
            tabla.DoarSpirala = true;
            tabla.Pregateste(0);
            panou.ArataInstructiuni(1, 2, "Spirala",
                "Apucă markerul cu <b>grip</b> și urmărește spirala de pe tablă, din punctul roșu spre exterior, cât de precis poți. " +
                "Când termini, apasă <b>Gata</b> pe tablă.",
                false, "", () =>
                {
                    tabla.Gata += LaSpirala;
                    astepSpirala = true;
                    tabla.Porneste();
                    panou.ArataBara("<b>Spirala</b> · proba 1 din 2", () => LaSpirala(RezultatStatie.Sarit));
                },
                "Proba 1 din 2 · mâna ta, fără tremor");
        }

        void LaSpirala(RezultatStatie r)
        {
            if (!astepSpirala) return;
            astepSpirala = false;
            tabla.Gata -= LaSpirala;
            var d = tabla.UltimulDesen;
            if (r.sarit || d == null || !d.areSpirala) rez.spiralaSarita = true;
            else
            {
                rez.abatereSpiralaMm = d.abatereSpiralaMm;
                rez.acoperireSpirala = d.acoperireSpirala;
            }
            tabla.DoarSpirala = false;
            tabla.Opreste();
            Audio.Sunete.Ding(panou.transform.position);
            StartCoroutine(DupaPauza(ArataProbaSarma));
        }

        // ---------------- proba 2: sârma ----------------

        void ArataProbaSarma()
        {
            if (sarma == null) { rez.sarmaSarita = true; ArataScor(); return; }
            sarma.Pregateste();
            panou.ArataInstructiuni(2, 2, "Sârma",
                "Apucă <b>bagheta</b> de lângă START și treci inelul de-a lungul sârmei până la FINAL, <b>fără s-o atingi</b>. " +
                "Când inelul atinge sârma, se face roșu și controllerul vibrează.",
                false, "", () =>
                {
                    sarma.Gata += LaSarma;
                    astepSarma = true;
                    sarma.Porneste();
                    panou.ArataBara("<b>Sârma</b> · proba 2 din 2", () =>
                    {
                        if (!astepSarma) return;
                        astepSarma = false;
                        sarma.Gata -= LaSarma;
                        var r = sarma.Termina();
                        rez.sarma = r;
                        if (r.progres < 0.05f) rez.sarmaSarita = true;
                        sarma.Opreste();
                        ArataScor();
                    });
                },
                "Proba 2 din 2 · mâna ta, fără tremor");
        }

        void LaSarma(RezultatSarma r)
        {
            if (!astepSarma) return;
            astepSarma = false;
            sarma.Gata -= LaSarma;
            rez.sarma = r;
            StartCoroutine(DupaPauza(() => { sarma.Opreste(); ArataScor(); }));
        }

        // ---------------- scorul ----------------

        void ArataScor()
        {
            rez.scorSpirala = rez.spiralaSarita ? 0f
                : Mathf.Clamp01(1f - rez.abatereSpiralaMm / abatereMaximaMm) * rez.acoperireSpirala;
            var s = rez.sarma;
            rez.scorSarma = rez.sarmaSarita ? 0f
                : Mathf.Clamp01(1f - s.atingeri / (float)Mathf.Max(1, atingeriMaxime)) *
                  Mathf.Clamp01(1f - s.timpInAtingere / timpAtingereMaxim) *
                  (s.terminat ? 1f : s.progres);
            int probe = (rez.spiralaSarita ? 0 : 1) + (rez.sarmaSarita ? 0 : 1);
            rez.scor = probe == 0 ? 0 : Mathf.RoundToInt(100f * (rez.scorSpirala + rez.scorSarma) / probe);

            string verdict = probe == 0 ? "Ai sărit peste ambele probe."
                           : rez.scor >= 85 ? "Mână foarte stabilă."
                           : rez.scor >= 65 ? "Mână stabilă."
                           : rez.scor >= 40 ? "Destul de bine. Mai încearcă o dată!"
                           : "Mâna a tremurat destul de mult. Încearcă din nou, mai încet.";
            string spirala = rez.spiralaSarita ? "Spirala: sărită"
                : $"Spirala: abatere <b>{rez.abatereSpiralaMm:0} mm</b>, parcursă {rez.acoperireSpirala * 100f:0}% → <b>{rez.scorSpirala * 100f:0}</b>/100";
            string sarmaTxt = rez.sarmaSarita ? "Sârma: sărită"
                : $"Sârma: <b>{s.atingeri}</b> {(s.atingeri == 1 ? "atingere" : "atingeri")}, {s.timpSecunde:0.0} s" +
                  (s.terminat ? "" : $" (ai ajuns la {s.progres * 100f:0}%)") + $" → <b>{rez.scorSarma * 100f:0}</b>/100";

            SesiuneTerminata?.Invoke(rez);
            Audio.Sunete.Ding(panou.transform.position);
            panou.ArataCard($"Scor de stabilitate: {rez.scor}/100",
                $"{verdict}\n\n{spirala}\n{sarmaTxt}",
                "Scor de joc pentru precizia mâinii. Nu înlocuiește un consult medical.",
                Termina);
        }

        IEnumerator DupaPauza(Action a)
        {
            yield return new WaitForSeconds(1.2f);
            a?.Invoke();
        }
    }
}
