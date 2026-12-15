using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace Unsteady.Joc
{
    /// <summary>
    /// Ține inelul baghetei pe sârmă, ca la jocul adevărat: inelul înconjoară sârma și nu poate ieși de pe ea.
    /// Rulează după transformerul obișnuit al XRI (care pune bagheta unde e mâna) și corectează poza:
    ///  1. întoarce bagheta ca inelul să fie perpendicular pe sârmă (păstrând rotirea mâinii în jurul sârmei);
    ///  2. dacă mâna trage mai tare, centrul inelului se oprește la distanța la care inelul atinge sârma.
    /// Atingerea se numără în continuare în SarmaJoc (inel roșu, bzzz, vibrație).
    /// </summary>
    public class InelPeSarma : XRBaseGrabTransformer
    {
        public SarmaJoc joc;
        /// <summary>true în frame-urile în care mâna a tras inelul până în sârmă.</summary>
        public bool LaLimita { get; private set; }

        protected override RegistrationMode registrationMode => RegistrationMode.Single;

        public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase,
                                     ref Pose targetPose, ref Vector3 localScale)
        {
            if (joc == null) return;
            Vector3 offset = new Vector3(0f, joc.razaInel, 0f);                 // centrul inelului, în coordonatele baghetei

            // unde vrea mâna să fie centrul inelului
            Vector3 c = targetPose.position + targetPose.rotation * offset;
            joc.CelMaiApropiatLume(c, out Vector3 q, out Vector3 tangenta);

            // 1. inelul perpendicular pe sârmă (normala inelului = axa Z a baghetei)
            Vector3 fata = targetPose.rotation * Vector3.forward;
            if (Vector3.Dot(fata, tangenta) < 0f) tangenta = -tangenta;
            Quaternion rot = Quaternion.FromToRotation(fata, tangenta) * targetPose.rotation;

            // 2. centrul inelului nu se depărtează de sârmă mai mult decât îi permite gaura
            float maxim = Mathf.Max(0.001f, joc.razaInel - joc.grosimeInel - joc.razaSarma);
            Vector3 d = c - q;
            d -= tangenta * Vector3.Dot(d, tangenta);                          // doar în planul inelului
            LaLimita = d.magnitude > maxim;
            if (LaLimita) d = d.normalized * maxim;
            c = q + d;

            targetPose = new Pose(c - rot * offset, rot);
        }
    }
}
