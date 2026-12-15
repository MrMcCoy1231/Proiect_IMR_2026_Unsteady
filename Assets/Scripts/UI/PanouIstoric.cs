using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unsteady.Date;

namespace Unsteady.UI
{
    /// <summary>
    /// Panoul „Istoric”, deschis din meniul de start: ultimele 10 sesiuni salvate pe cască
    /// și, pentru „Testează-ți mâna”, cel mai bun scor și dacă ai progresat față de testul de dinainte.
    /// Se construiește din meniul Unsteady → 15. Datele vin din Unsteady.Date.Istoric.
    /// </summary>
    public class PanouIstoric : MonoBehaviour
    {
        [Header("Legături (completate de Unsteady → 15)")]
        public StartMenu meniu;
        public TMP_Text titlu;
        public TMP_Text rezumatTest;
        public TMP_Text lista;
        public Button inapoi;

        [Header("Setări")]
        [Tooltip("Câte sesiuni apar în listă.")]
        public int numarSesiuni = 10;

        [Header("Culori (din moodboard)")]
        public Color turcoaz = new Color32(0x3A, 0xA6, 0xA0, 0xFF);
        public Color coral = new Color32(0xF2, 0x6D, 0x5B, 0xFF);

        void Awake()
        {
            if (inapoi != null) { inapoi.onClick.RemoveListener(Inapoi); inapoi.onClick.AddListener(Inapoi); }
        }

#if UNITY_EDITOR
        // Comenzi de test (Temp/unsteady_cmd.txt). Panoul stă ascuns, deci îl căutăm și printre obiectele inactive.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ComenziDev()
        {
            Unsteady.Dev.DevComenzi.Inregistreaza("istoric_arata", () => Gaseste()?.Arata());
            Unsteady.Dev.DevComenzi.Inregistreaza("istoric_inapoi", () => Gaseste()?.Inapoi());
            Unsteady.Dev.DevComenzi.Inregistreaza("istoric_buton", () =>
            {
                // apasă butonul „Istoric” din meniu, exact ca utilizatorul
                foreach (var b in FindObjectsByType<Button>())
                    if (b.name == "Buton_Istoric") { b.onClick.Invoke(); return; }
                Debug.LogWarning("[Istoric] Nu găsesc butonul Buton_Istoric activ.");
            });
        }

        static PanouIstoric Gaseste() => FindAnyObjectByType<PanouIstoric>(FindObjectsInactive.Include);
#endif

        void OnEnable()
        {
            Istoric.Schimbat -= Actualizeaza;
            Istoric.Schimbat += Actualizeaza;
            Actualizeaza();
        }

        void OnDisable() => Istoric.Schimbat -= Actualizeaza;

        void Update()
        {
            // dacă pornește un mod (ex: F8 în Editor) cât timp panoul e deschis, panoul se închide singur
            bool empatie = Unsteady.Flux.EmpatieFlow.Instance != null && Unsteady.Flux.EmpatieFlow.Instance.Activ;
            bool test = Unsteady.Flux.TestMainaFlow.Instance != null && Unsteady.Flux.TestMainaFlow.Instance.Activ;
            if (empatie || test) gameObject.SetActive(false);
        }

        /// <summary>Apelat de butonul „Istoric” din meniul de start.</summary>
        public void Arata()
        {
            var canvas = GetComponent<Canvas>();
            if (canvas != null && canvas.worldCamera == null) canvas.worldCamera = Camera.main;
            if (meniu != null)
            {
                transform.SetPositionAndRotation(meniu.transform.position, meniu.transform.rotation);
                meniu.gameObject.SetActive(false);
            }
            gameObject.SetActive(true);
            Actualizeaza();
        }

        /// <summary>Butonul „Înapoi”: închide panoul și arată din nou meniul de start.</summary>
        public void Inapoi()
        {
            gameObject.SetActive(false);
            if (meniu != null) meniu.ShowMenu();
        }

        public void Actualizeaza()
        {
            if (rezumatTest != null) rezumatTest.text = TextTest();
            if (lista != null) lista.text = TextLista();
        }

        string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        string TextTest()
        {
            int best = Istoric.CelMaiBunScor();
            if (best < 0)
                return "<b>Testează-ți mâna:</b> încă nu ai niciun scor. Fă testul din meniul de start.";

            var sb = new StringBuilder();
            sb.Append($"<b>Testează-ți mâna:</b> cel mai bun scor <b>{best}</b>/100");
            if (Istoric.Progres(out int ultimul, out int dif))
            {
                sb.Append($" · ultimul <b>{ultimul}</b>");
                if (dif > 0) sb.Append($" · <color=#{Hex(turcoaz)}>ai progresat: +{dif} față de testul de dinainte</color>");
                else if (dif < 0) sb.Append($" · <color=#{Hex(coral)}>{dif} față de testul de dinainte</color>");
                else sb.Append(" · la fel ca testul de dinainte");
            }
            else sb.Append(" · fă testul încă o dată ca să vezi dacă ai progresat");
            return sb.ToString();
        }

        string TextLista()
        {
            var ses = Istoric.Ultimele(Mathf.Max(1, numarSesiuni));
            if (ses.Count == 0) return "<i>Nu ai nicio sesiune salvată încă.\nTermină modul Empatie sau „Testează-ți mâna” și rezultatul apare aici.</i>";

            var sb = new StringBuilder();
            foreach (var s in ses)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append($"<color=#AAAAAA>{DataScurta(s)}</color>  ");
                sb.Append(s.EsteTest ? LinieTest(s) : LinieEmpatie(s));
            }
            return sb.ToString();
        }

        static string DataScurta(SesiuneSalvata s)
        {
            if (s.ticks > 0)
            {
                var d = new System.DateTime(s.ticks);
                return d.ToString("dd.MM HH:mm", CultureInfo.InvariantCulture);
            }
            return s.data ?? "";
        }

        string LinieTest(SesiuneSalvata s)
        {
            if (s.spiralaSarita && s.sarmaSarita) return "<b>Testează-ți mâna</b> · ai sărit peste ambele probe";
            string spirala = s.spiralaSarita ? "spirala sărită" : $"spirala {s.scorSpirala * 100f:0}";
            string sarma = s.sarmaSarita ? "sârma sărită" : $"sârma {s.scorSarma * 100f:0} ({s.sarmaAtingeri} {(s.sarmaAtingeri == 1 ? "atingere" : "atingeri")})";
            return $"<b>Testează-ți mâna</b> · scor <b>{s.scorStabilitate}</b>/100 <size=85%>({spirala}, {sarma})</size>";
        }

        string LinieEmpatie(SesiuneSalvata s)
        {
            // timpul total fără / cu tremor, doar pe stațiile făcute la ambele încercări
            var fara = new Dictionary<string, IncercareSalvata>();
            var cu = new Dictionary<string, IncercareSalvata>();
            IncercareSalvata cana = null;
            foreach (var i in s.incercari)
            {
                if (i == null || i.sarit) continue;
                if (i.incercare == "fără tremor") fara[i.statie ?? ""] = i;
                else if (i.incercare == "cu tremor") cu[i.statie ?? ""] = i;
                else if (i.incercare == "cana adaptată") cana = i;
            }
            float tFara = 0, tCu = 0; int n = 0;
            foreach (var kv in fara)
                if (cu.TryGetValue(kv.Key, out var c)) { tFara += kv.Value.timpSecunde; tCu += c.timpSecunde; n++; }

            var sb = new StringBuilder();
            sb.Append($"<b>Empatie</b> · {s.nivel}, {s.profil}");
            if (n == 0) sb.Append(" · <i>stații sărite</i>");
            else sb.Append($" · <color=#{Hex(turcoaz)}>{tFara:0} s</color> fără → <color=#{Hex(coral)}>{tCu:0} s</color> cu tremor");
            if (cana != null)
            {
                string cuPahar = cu.TryGetValue(cana.statie ?? "", out var p) ? $" (paharul: {p.greseli} ml)" : "";
                sb.Append($" <size=85%>· cana adaptată: {cana.greseli} ml vărsați{cuPahar}</size>");
            }
            return sb.ToString();
        }
    }
}
