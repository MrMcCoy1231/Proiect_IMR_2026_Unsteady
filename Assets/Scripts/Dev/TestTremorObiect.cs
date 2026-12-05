#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Unsteady.Tremor;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Unsteady.Dev
{
    /// <summary>
    /// Doar în Editor, în Play: F10 verifică dacă obiectul ținut în mână tremură odată cu mâna.
    /// Prinde paharul cu mâna dreaptă (prin cod), pornește tremorul Moderat 2 secunde și scrie
    /// în consolă cât s-a mișcat mâna (pivotul) și cât s-a mișcat paharul, față de controller.
    /// </summary>
    public class TestTremorObiect : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Creeaza()
        {
            var go = new GameObject("[Dev] Test tremor obiect (F10)");
            go.hideFlags = HideFlags.DontSave;
            DontDestroyOnLoad(go);
            go.AddComponent<TestTremorObiect>();
        }

        bool ruleaza;

        void Start() => DevComenzi.Inregistreaza("tremor_obiect", () => { if (!ruleaza) StartCoroutine(Test()); });

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (!ruleaza && Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame)
                StartCoroutine(Test());
#endif
        }

        IEnumerator Test()
        {
            ruleaza = true;
            var mana = FindMana();
            var manager = TremorManager.Instance;
            var im = FindAnyObjectByType<XRInteractionManager>();
            XRGrabInteractable obiect = null;
            foreach (var g in FindObjectsByType<XRGrabInteractable>())
                if (g.GetComponent<global::Pahar>() != null) { obiect = g; break; }
            if (obiect == null) obiect = FindAnyObjectByType<XRGrabInteractable>();

            if (mana == null || manager == null || im == null || obiect == null)
            {
                Debug.LogWarning($"[TestTremor] Lipsește ceva: mână={mana != null} manager={manager != null} im={im != null} obiect={obiect != null}");
                ruleaza = false; yield break;
            }
            NearFarInteractor nf = mana.GetComponentInChildren<NearFarInteractor>(true);
            if (nf == null) { Debug.LogWarning("[TestTremor] Nu găsesc NearFarInteractor sub mâna dreaptă."); ruleaza = false; yield break; }

            var rb = obiect.GetComponent<Rigidbody>();
            Vector3 p0 = obiect.transform.position; Quaternion r0 = obiect.transform.rotation;
            var nivel0 = manager.Level;

            manager.SetLevel(TremorLevel.Moderat);
            im.SelectEnter((IXRSelectInteractor)nf, (IXRSelectInteractable)obiect);
            yield return new WaitForSeconds(0.8f); // tremorul pornește lin (~0.5 s)

            var pivot = mana.Pivot;
            var ctrl = mana.transform;
            var pPivot = new List<Vector3>(); var pObj = new List<Vector3>();
            float t = 0f;
            while (t < 2f)
            {
                yield return null;
                t += Time.deltaTime;
                pPivot.Add(ctrl.InverseTransformPoint(pivot.position));
                pObj.Add(ctrl.InverseTransformPoint(obiect.transform.position));
            }
            bool tinut = obiect.isSelected;
            im.SelectExit((IXRSelectInteractor)nf, (IXRSelectInteractable)obiect);
            manager.SetLevel(nivel0);

            if (rb != null) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            obiect.transform.SetPositionAndRotation(p0, r0);
            if (rb != null) { rb.position = p0; rb.rotation = r0; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }

            Debug.Log($"[TestTremor] Obiect: {obiect.name}, ținut tot timpul: {tinut}, interactor: {nf.name}, cadre: {pObj.Count}\n" +
                      $"  mâna (pivot): {Rms(pPivot) * 1000f:0.0} mm RMS față de controller\n" +
                      $"  obiectul:     {Rms(pObj) * 1000f:0.0} mm RMS față de controller\n" +
                      "  Dacă obiectul are mult mai puțin decât mâna, ceva netezește atașarea.");
            ruleaza = false;
        }

        static TremorHand FindMana()
        {
            foreach (var h in FindObjectsByType<TremorHand>())
                if (h.side == TremorHand.Side.Right && h.isActiveAndEnabled) return h;
            return null;
        }

        static float Rms(List<Vector3> v)
        {
            if (v.Count == 0) return 0f;
            Vector3 m = Vector3.zero; foreach (var x in v) m += x; m /= v.Count;
            float s = 0f; foreach (var x in v) s += (x - m).sqrMagnitude;
            return Mathf.Sqrt(s / v.Count);
        }
    }
}
#endif
