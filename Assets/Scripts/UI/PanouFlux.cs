using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Unsteady.UI
{
    /// <summary>
    /// Panourile modului Empatie: tutorial, alegerea tremorului, instrucțiunile fiecărei stații,
    /// bara din timpul încercării, cardul informativ și ecranul de rezultate.
    /// Se construiește din meniul Unsteady → 7. Îl controlează EmpatieFlow.
    /// </summary>
    public class PanouFlux : MonoBehaviour
    {
        [Header("Pagini")]
        public GameObject tutorial;
        public GameObject setari;
        public GameObject instructiuni;
        public GameObject bara;
        public GameObject card;
        public GameObject rezultate;

        [Header("Tutorial")]
        public Button tutorialOk;

        [Header("Alegerea tremorului")]
        public TMP_Text setariAles;
        public Button setariContinua;

        [Header("Instrucțiuni")]
        public TMP_Text instrStatie;
        public TMP_Text instrTitlu;
        public TMP_Text instrText;
        public TMP_Text instrIncercare;
        public Image instrBadge;
        public Button instrStart;

        [Header("Bara din timpul încercării")]
        public TMP_Text baraText;
        public Button baraSari;

        [Header("Card informativ")]
        public TMP_Text cardTitlu;
        public TMP_Text cardText;
        public TMP_Text cardSursa;
        public Button cardContinua;

        [Header("Rezultate")]
        public GameObject[] rezRanduri;
        public TMP_Text[] rezNume;
        public TMP_Text[] rezFara;
        public TMP_Text[] rezCu;
        public TMP_Text rezRezumat;
        public Button rezRefa;
        public Button rezAltNivel;
        public Button rezMeniu;

        [Header("Culori (din moodboard)")]
        public Color turcoaz = new Color32(0x3A, 0xA6, 0xA0, 0xFF);
        public Color coral = new Color32(0xF2, 0x6D, 0x5B, 0xFF);

        Func<string> descriereSetari;

        void Start()
        {
            var canvas = GetComponent<Canvas>();
            if (canvas != null && canvas.worldCamera == null) canvas.worldCamera = Camera.main;
        }

        void Update()
        {
            if (setari != null && setari.activeSelf && setariAles != null && descriereSetari != null)
                setariAles.text = descriereSetari();
        }

        void ArataDoar(GameObject pagina)
        {
            gameObject.SetActive(true);
            foreach (var p in new[] { tutorial, setari, instructiuni, bara, card, rezultate })
                if (p != null) p.SetActive(p == pagina);
        }

        static void Leaga(Button b, Action a)
        {
            if (b == null) return;
            b.onClick.RemoveAllListeners();
            if (a != null) b.onClick.AddListener(() => a());
        }

        public void Ascunde() => gameObject.SetActive(false);

        /// <summary>Pentru test în Editor (F8): apasă butonul principal al paginii afișate.</summary>
        public void ApasaButonulPrincipal()
        {
            if (!gameObject.activeInHierarchy) return;
            Button b = null;
            if (tutorial && tutorial.activeSelf) b = tutorialOk;
            else if (setari && setari.activeSelf) b = setariContinua;
            else if (instructiuni && instructiuni.activeSelf) b = instrStart;
            else if (bara && bara.activeSelf) b = baraSari;
            else if (card && card.activeSelf) b = cardContinua;
            else if (rezultate && rezultate.activeSelf) b = rezMeniu;
            if (b != null) b.onClick.Invoke();
        }

        public void ArataTutorial(Action ok)
        {
            ArataDoar(tutorial);
            Leaga(tutorialOk, ok);
        }

        public void ArataSetari(Func<string> descriere, Action continua)
        {
            descriereSetari = descriere;
            ArataDoar(setari);
            Leaga(setariContinua, continua);
        }

        public void ArataInstructiuni(int nr, int total, string titlu, string text, bool cuTremor, string nivel, Action start,
                                      string etichetaIncercare = null)
        {
            ArataDoar(instructiuni);
            if (instrStatie) instrStatie.text = $"Stația {nr} din {total}";
            if (instrTitlu) instrTitlu.text = titlu;
            if (instrText) instrText.text = text;
            if (instrIncercare)
                instrIncercare.text = etichetaIncercare ??
                    (cuTremor ? $"Încercarea 2 din 2 · cu tremor ({nivel})" : "Încercarea 1 din 2 · fără tremor");
            if (instrBadge) instrBadge.color = cuTremor ? coral : turcoaz;
            Leaga(instrStart, start);
        }

        public void ArataBara(string text, Action sari)
        {
            ArataDoar(bara);
            if (baraText) baraText.text = text;
            Leaga(baraSari, sari);
        }

        public void ArataCard(string titlu, string text, string sursa, Action continua)
        {
            ArataDoar(card);
            if (cardTitlu) cardTitlu.text = titlu;
            if (cardText) cardText.text = text;
            if (cardSursa) cardSursa.text = sursa;
            Leaga(cardContinua, continua);
        }

        public void ArataRezultate(IList<string> nume, IList<string> fara, IList<string> cu, string rezumat,
                                   Action refa, Action altNivel, Action meniu)
        {
            ArataDoar(rezultate);
            for (int i = 0; i < (rezRanduri?.Length ?? 0); i++)
            {
                bool are = i < nume.Count;
                if (rezRanduri[i]) rezRanduri[i].SetActive(are);
                if (!are) continue;
                if (rezNume != null && i < rezNume.Length && rezNume[i]) rezNume[i].text = nume[i];
                if (rezFara != null && i < rezFara.Length && rezFara[i]) rezFara[i].text = fara[i];
                if (rezCu != null && i < rezCu.Length && rezCu[i]) rezCu[i].text = cu[i];
            }
            if (rezRezumat)
            {
                // rezumatul poate avea 3 rânduri (cu cana adaptată): micșorăm fontul cât să încapă deasupra butoanelor
                if (!rezRezumat.enableAutoSizing)
                {
                    rezRezumat.fontSizeMax = rezRezumat.fontSize;
                    rezRezumat.fontSizeMin = 14f;
                    rezRezumat.enableAutoSizing = true;
                }
                rezRezumat.text = rezumat;
            }
            Leaga(rezRefa, refa);
            Leaga(rezAltNivel, altNivel);
            Leaga(rezMeniu, meniu);
        }

        // ---------------- desenele de pe tablă, una lângă alta ----------------

        RectTransform desene;
        UILinii[] dGhidaj, dTrasee;   // 0 = cuvânt fără, 1 = cuvânt cu, 2 = spirală fără, 3 = spirală cu
        TMP_Text[] dEtichete;
        static readonly Color CuloareScris = new Color(0.12f, 0.20f, 0.55f);
        static readonly Color CuloareGhidaj = new Color(0.62f, 0.68f, 0.74f);

        /// <summary>
        /// Arată, în dreapta rezultatelor, cuvântul și spirala de la încercarea fără tremor și de la cea cu tremor.
        /// Oricare poate lipsi (null) — atunci celula rămâne goală.
        /// </summary>
        public void ArataDesene(Unsteady.Tabla.DesenTabla fara, Unsteady.Tabla.DesenTabla cu)
        {
            if (rezultate == null) return;
            if (desene == null) ConstruiesteDesene();
            desene.gameObject.SetActive(fara != null || cu != null);
            var d = new[] { fara, cu };
            for (int i = 0; i < 2; i++)
            {
                var x = d[i];
                // cuvântul: toată lățimea tablei, un rând și jumătate în jurul rândului
                if (x != null)
                {
                    var zc = new Rect(-x.jumLatime * 0.9f, x.yRand - x.inaltimeRand * 0.9f, x.jumLatime * 1.8f, x.inaltimeRand * 1.8f);
                    dGhidaj[i].Seteaza(new[]
                    {
                        new[] { new Vector2(zc.xMin, x.yRand + x.inaltimeRand * 0.5f), new Vector2(zc.xMax, x.yRand + x.inaltimeRand * 0.5f) },
                        new[] { new Vector2(zc.xMin, x.yRand - x.inaltimeRand * 0.5f), new Vector2(zc.xMax, x.yRand - x.inaltimeRand * 0.5f) },
                    }, zc, 2f);
                    dTrasee[i].Seteaza(x.cuvant, zc, 3f);
                }
                else { dGhidaj[i].Seteaza(null, new Rect(0, 0, 1, 1), 1f); dTrasee[i].Seteaza(null, new Rect(0, 0, 1, 1), 1f); }

                // spirala: un pătrat în jurul ei
                if (x != null && x.areSpirala)
                {
                    float R = x.RazaMaxSpirala * 1.12f;
                    var zs = new Rect(x.centruSpirala.x - R, x.centruSpirala.y - R, 2f * R, 2f * R);
                    dGhidaj[2 + i].Seteaza(new[] { x.GhidajSpirala(200).ToArray() }, zs, 5f);
                    dTrasee[2 + i].Seteaza(x.spirala, zs, 2.5f);
                    dEtichete[i].text = $"abatere <b>{x.abatereSpiralaMm:0} mm</b>\nparcursă {x.acoperireSpirala * 100f:0}%";
                }
                else
                {
                    dGhidaj[2 + i].Seteaza(null, new Rect(0, 0, 1, 1), 1f); dTrasee[2 + i].Seteaza(null, new Rect(0, 0, 1, 1), 1f);
                    dEtichete[i].text = x == null ? "" : "fără spirală";
                }
            }
        }

        public void AscundeDesene()
        {
            if (desene != null) desene.gameObject.SetActive(false);
        }

        void ConstruiesteDesene()
        {
            var parinte = (RectTransform)rezultate.transform;
            var panou = (RectTransform)transform;
            float W = panou.rect.width;
            desene = NouRT("Desene", parinte);
            desene.anchorMin = desene.anchorMax = new Vector2(0.5f, 0.5f);
            desene.sizeDelta = new Vector2(430, panou.rect.height);
            desene.anchoredPosition = new Vector2(W * 0.5f + 20 + 215, 0);
            Img(desene, "Fundal", new Color(0.08f, 0.09f, 0.11f, 0.94f), Vector2.zero, desene.sizeDelta);

            float H = panou.rect.height;
            Txt(desene, "Titlu", "Desenele tale", 34, FontStyles.Bold, new Vector2(0, H * 0.5f - 38), new Vector2(400, 50), Color.white);
            Txt(desene, "Cap_Fara", "Fără tremor", 22, FontStyles.Bold, new Vector2(-102, H * 0.5f - 82), new Vector2(190, 34), turcoaz);
            Txt(desene, "Cap_Cu", "Cu tremor", 22, FontStyles.Bold, new Vector2(102, H * 0.5f - 82), new Vector2(190, 34), coral);

            dGhidaj = new UILinii[4]; dTrasee = new UILinii[4]; dEtichete = new TMP_Text[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -102 : 102;
                // cuvântul
                var c1 = Img(desene, i == 0 ? "Cuvant_Fara" : "Cuvant_Cu", new Color(0.96f, 0.96f, 0.94f), new Vector2(x, H * 0.5f - 155), new Vector2(194, 104));
                dGhidaj[i] = Linii(c1.rectTransform, "Ghidaj", CuloareGhidaj);
                dTrasee[i] = Linii(c1.rectTransform, "Scris", CuloareScris);
                // spirala
                var c2 = Img(desene, i == 0 ? "Spirala_Fara" : "Spirala_Cu", new Color(0.96f, 0.96f, 0.94f), new Vector2(x, -62), new Vector2(176, 176));
                dGhidaj[2 + i] = Linii(c2.rectTransform, "Ghidaj", CuloareGhidaj);
                dTrasee[2 + i] = Linii(c2.rectTransform, "Scris", CuloareScris);
                dEtichete[i] = Txt(desene, i == 0 ? "Eticheta_Fara" : "Eticheta_Cu", "", 17, FontStyles.Normal,
                                   new Vector2(x, -176), new Vector2(190, 44), new Color(1, 1, 1, 0.8f));
            }
            Txt(desene, "Nota", "Spirala e un test clinic clasic pentru tremor.", 16,
                FontStyles.Italic, new Vector2(0, -H * 0.5f + 18), new Vector2(400, 26), new Color(1, 1, 1, 0.6f));
        }

        static RectTransform NouRT(string nume, RectTransform parinte)
        {
            var go = new GameObject(nume, typeof(RectTransform));
            go.transform.SetParent(parinte, false);
            return (RectTransform)go.transform;
        }

        static Image Img(RectTransform parinte, string nume, Color c, Vector2 pos, Vector2 size)
        {
            var r = NouRT(nume, parinte);
            r.anchoredPosition = pos; r.sizeDelta = size;
            var img = r.gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = false;
            return img;
        }

        static UILinii Linii(RectTransform parinte, string nume, Color c)
        {
            var r = NouRT(nume, parinte);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(6, 6); r.offsetMax = new Vector2(-6, -6);
            var l = r.gameObject.AddComponent<UILinii>();
            l.color = c; l.raycastTarget = false;
            return l;
        }

        static TMP_Text Txt(RectTransform parinte, string nume, string text, float size, FontStyles stil, Vector2 pos, Vector2 sz, Color c)
        {
            var r = NouRT(nume, parinte);
            r.anchoredPosition = pos; r.sizeDelta = sz;
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.fontStyle = stil; t.color = c;
            t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
            return t;
        }
    }
}
