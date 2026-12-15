using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using Unsteady.Flux;
using Unsteady.Tremor;

namespace Unsteady.Date
{
    /// <summary>Rezultatul unei încercări dintr-o stație (modul Empatie), așa cum se salvează în JSON.</summary>
    [Serializable]
    public class IncercareSalvata
    {
        public string statie;       // ex: "Toarnă apă"
        public string incercare;    // "fără tremor", "cu tremor", "cana adaptată"
        public float timpSecunde;
        public int greseli;         // greșeli, ieșiri din rând sau ml vărsați
        public string etichetaGreseli;
        public float scor;          // 0..1
        public string detalii;
        public bool sarit;
    }

    /// <summary>O sesiune terminată, din oricare mod. Câmpurile modului F rămân goale la Empatie și invers.</summary>
    [Serializable]
    public class SesiuneSalvata
    {
        public const string ModEmpatie = "Empatie";
        public const string ModTest = "Testează-ți mâna";

        public string data;          // "2026-12-14 20:58:03", ora locală a căștii
        public long ticks;           // aceeași dată, pentru sortare
        public string mod;           // ModEmpatie sau ModTest
        public string nivel;         // nivelul de tremor (doar Empatie)
        public string profil;        // profilul de tremor (doar Empatie)

        // ---- Empatie ----
        public List<IncercareSalvata> incercari = new List<IncercareSalvata>();
        public string rezumat;

        // ---- Testează-ți mâna ----
        public int scorStabilitate = -1;   // 0..100; -1 = nu e o sesiune de test
        public float scorSpirala, scorSarma;          // 0..1
        public float abatereSpiralaMm, acoperireSpirala;
        public bool spiralaSarita, sarmaSarita;
        public int sarmaAtingeri;
        public float sarmaTimpInAtingere, sarmaTimpSecunde, sarmaProgres;
        public bool sarmaTerminat;

        public bool EsteTest => mod == ModTest;
        /// <summary>Sesiune de test în care s-a făcut cel puțin o probă (are sens în „cel mai bun scor”).</summary>
        public bool TestValid => EsteTest && scorStabilitate >= 0 && !(spiralaSarita && sarmaSarita);
    }

    [Serializable]
    class FisierIstoric
    {
        public int versiune = 1;
        public List<SesiuneSalvata> sesiuni = new List<SesiuneSalvata>();
    }

    /// <summary>
    /// Istoricul rezultatelor, salvat pe cască într-un fișier JSON (JsonUtility):
    /// Application.persistentDataPath/istoric.json → pe Quest: Android/data/com.unsteady.imr/files/istoric.json.
    /// Ascultă singur EmpatieFlow.SesiuneTerminata și TestMainaFlow.SesiuneTerminata, deci nu trebuie pus în scenă.
    /// Păstrează ultimele MaxSesiuni sesiuni (cele mai vechi se șterg).
    /// </summary>
    public static class Istoric
    {
        public const int MaxSesiuni = 50;
        public const string NumeFisier = "istoric.json";

        /// <summary>Trimis după fiecare sesiune salvată (ex: ca să se actualizeze panoul).</summary>
        public static event Action Schimbat;

        static FisierIstoric date;

        public static string Cale => Path.Combine(Application.persistentDataPath, NumeFisier);
        static string CaleTemp => Cale + ".tmp";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reseteaza()
        {
            // cu „Enter Play Mode” fără reîncărcarea domeniului, câmpurile statice rămân de la rularea trecută
            date = null;
            Schimbat = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Aboneaza()
        {
            EmpatieFlow.SesiuneTerminata -= LaEmpatie;
            EmpatieFlow.SesiuneTerminata += LaEmpatie;
            TestMainaFlow.SesiuneTerminata -= LaTest;
            TestMainaFlow.SesiuneTerminata += LaTest;
        }

        // ---------------- citire ----------------

        /// <summary>Toate sesiunile salvate, de la cea mai veche la cea mai nouă. Nu modificați lista.</summary>
        public static IReadOnlyList<SesiuneSalvata> Toate
        {
            get { Asigura(); return date.sesiuni; }
        }

        /// <summary>Ultimele n sesiuni, cea mai nouă prima.</summary>
        public static List<SesiuneSalvata> Ultimele(int n)
        {
            Asigura();
            var l = new List<SesiuneSalvata>();
            for (int i = date.sesiuni.Count - 1; i >= 0 && l.Count < n; i--) l.Add(date.sesiuni[i]);
            return l;
        }

        /// <summary>Cel mai bun scor la „Testează-ți mâna” (-1 dacă nu există niciun test).</summary>
        public static int CelMaiBunScor()
        {
            Asigura();
            int best = -1;
            foreach (var s in date.sesiuni) if (s.TestValid && s.scorStabilitate > best) best = s.scorStabilitate;
            return best;
        }

        /// <summary>Ultimul scor la test și diferența față de testul de dinainte. false dacă sunt mai puțin de două teste.</summary>
        public static bool Progres(out int ultimul, out int diferenta)
        {
            Asigura();
            ultimul = -1; diferenta = 0;
            int gasite = 0, anterior = -1;
            for (int i = date.sesiuni.Count - 1; i >= 0 && gasite < 2; i--)
            {
                var s = date.sesiuni[i];
                if (!s.TestValid) continue;
                if (gasite == 0) ultimul = s.scorStabilitate; else anterior = s.scorStabilitate;
                gasite++;
            }
            if (gasite < 2) return false;
            diferenta = ultimul - anterior;
            return true;
        }

        public static int NumarTeste()
        {
            Asigura();
            int n = 0;
            foreach (var s in date.sesiuni) if (s.TestValid) n++;
            return n;
        }

        // ---------------- scriere ----------------

        public static void Adauga(SesiuneSalvata s)
        {
            if (s == null) return;
            Asigura();
            date.sesiuni.Add(s);
            while (date.sesiuni.Count > MaxSesiuni) date.sesiuni.RemoveAt(0);
            Scrie();
            try { Schimbat?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Șterge tot istoricul (fișierul rămâne, gol). Folosit doar la teste.</summary>
        public static void Goleste()
        {
            Asigura();
            date.sesiuni.Clear();
            Scrie();
            try { Schimbat?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
        }

        // ---------------- evenimentele fluxurilor ----------------

        static void LaEmpatie(SesiuneEmpatie e)
        {
            try { Adauga(DinEmpatie(e)); }
            catch (Exception ex) { Debug.LogException(ex); }   // istoricul nu are voie să strice ecranul de rezultate
        }

        static void LaTest(RezultatTestMana r)
        {
            try { Adauga(DinTest(r)); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        public static SesiuneSalvata DinEmpatie(SesiuneEmpatie e)
        {
            var s = NouaSesiune(e.data, SesiuneSalvata.ModEmpatie);
            s.nivel = TremorManager.LevelName(e.nivel);
            s.profil = TremorManager.ProfileName(e.profil);
            s.rezumat = FaraTaguri(e.rezumat);
            int n = e.statii != null ? e.statii.Length : 0;
            for (int i = 0; i < n; i++)
            {
                string nume = e.statii[i];
                if (e.faraTremor != null && i < e.faraTremor.Length) s.incercari.Add(Incercare(nume, "fără tremor", e.faraTremor[i]));
                if (e.cuTremor != null && i < e.cuTremor.Length) s.incercari.Add(Incercare(nume, "cu tremor", e.cuTremor[i]));
                // a treia încercare există doar la stațiile care o au (turnatul, cu cana adaptată);
                // la celelalte EmpatieFlow trimite „sărit”, așa că o păstrăm doar dacă a fost făcută
                if (e.extra != null && i < e.extra.Length && !e.extra[i].sarit) s.incercari.Add(Incercare(nume, "cana adaptată", e.extra[i]));
            }
            return s;
        }

        public static SesiuneSalvata DinTest(RezultatTestMana r)
        {
            var s = NouaSesiune(r.data, SesiuneSalvata.ModTest);
            s.scorStabilitate = Mathf.Clamp(r.scor, 0, 100);
            s.scorSpirala = Finit(r.scorSpirala);
            s.scorSarma = Finit(r.scorSarma);
            s.abatereSpiralaMm = Finit(r.abatereSpiralaMm);
            s.acoperireSpirala = Finit(r.acoperireSpirala);
            s.spiralaSarita = r.spiralaSarita;
            s.sarmaSarita = r.sarmaSarita;
            s.sarmaAtingeri = r.sarma.atingeri;
            s.sarmaTimpInAtingere = Finit(r.sarma.timpInAtingere);
            s.sarmaTimpSecunde = Finit(r.sarma.timpSecunde);
            s.sarmaProgres = Finit(r.sarma.progres);
            s.sarmaTerminat = r.sarma.terminat;
            return s;
        }

        static SesiuneSalvata NouaSesiune(DateTime d, string mod)
        {
            if (d == default) d = DateTime.Now;
            return new SesiuneSalvata
            {
                data = d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                ticks = d.Ticks,
                mod = mod,
            };
        }

        static IncercareSalvata Incercare(string statie, string incercare, RezultatStatie r) => new IncercareSalvata
        {
            statie = statie,
            incercare = incercare,
            timpSecunde = Finit(r.timpSecunde),
            greseli = r.greseli,
            etichetaGreseli = r.etichetaGreseli,
            scor = Finit(r.scor),
            detalii = FaraTaguri(r.detalii),
            sarit = r.sarit,
        };

        // JsonUtility scrie NaN / Infinity ca text invalid; le înlocuim cu 0.
        static float Finit(float f) => float.IsNaN(f) || float.IsInfinity(f) ? 0f : f;

        // Rezumatul din flux are taguri TextMeshPro (<b>, <size=80%>...); în fișier le scoatem.
        static string FaraTaguri(string s) =>
            string.IsNullOrEmpty(s) ? s : System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", "");

        // ---------------- fișierul ----------------

        static void Asigura()
        {
            if (date != null) return;
            date = Citeste() ?? new FisierIstoric();
            if (date.sesiuni == null) date.sesiuni = new List<SesiuneSalvata>();
            date.sesiuni.RemoveAll(x => x == null);
        }

        static FisierIstoric Citeste()
        {
            string cale = Cale;
            // dacă aplicația s-a oprit chiar în timpul unei salvări, a rămas doar fișierul temporar
            if (!File.Exists(cale) && File.Exists(CaleTemp)) cale = CaleTemp;
            if (!File.Exists(cale)) return null;
            try
            {
                string json = File.ReadAllText(cale);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<FisierIstoric>(json);
            }
            catch (Exception e)
            {
                // fișier stricat: îl păstrăm deoparte și începem unul nou, ca să nu pierdem datele vechi de tot
                Debug.LogWarning($"[Istoric] Nu pot citi {cale}: {e.Message}. Îl redenumesc în {NumeFisier}.stricat și încep un istoric nou.");
                try { File.Copy(cale, Cale + ".stricat", true); } catch { }
                return null;
            }
        }

        static void Scrie()
        {
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                string json = JsonUtility.ToJson(date, true);
                // scriem întâi într-un fișier temporar, ca o întrerupere să nu lase un istoric pe jumătate
                File.WriteAllText(CaleTemp, json);
                if (File.Exists(Cale)) File.Delete(Cale);
                File.Move(CaleTemp, Cale);
                Debug.Log($"[Istoric] Sesiune salvată ({date.sesiuni.Count} în total) în {Cale}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Istoric] Nu am putut salva istoricul: {e.Message}");
            }
        }
    }
}
