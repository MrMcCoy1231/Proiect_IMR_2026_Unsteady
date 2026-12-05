using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Transformă paharul plin într-o „cană adaptată” pentru a treia încercare de la turnat:
///  - mai grea: în mână tremură mai puțin (o simulăm netezind mișcarea paharului ținut, ca o inerție mai mare);
///  - capac cu deschidere mică: apa iese mai încet și jetul e mai subțire.
/// Activeaza() / Dezactiveaza() pun la loc exact valorile de dinainte. Se adaugă singur din StatieTurnare.
/// </summary>
[DisallowMultipleComponent]
public class CanaAdaptata : MonoBehaviour
{
    [Tooltip("Cât de mult netezește tremorul paharului ținut (mai mic = mai greu, mai „leneș”). 8 ≈ tremorul de 5 Hz scade de câteva ori.")]
    public float netezire = 8f;
    [Tooltip("De câte ori e mai greu decât paharul obișnuit.")]
    public float factorMasa = 3f;
    [Tooltip("Cât din debitul obișnuit lasă capacul să iasă.")]
    [Range(0.1f, 1f)] public float factorDebit = 0.5f;
    [Tooltip("Cât din grosimea obișnuită are jetul.")]
    [Range(0.1f, 1f)] public float factorJet = 0.6f;
    public Color culoareCapac = new Color(0.30f, 0.62f, 0.85f);

    public bool Activa { get; private set; }

    Pahar pahar; XRGrabInteractable grab; Rigidbody rb; GameObject capac;
    bool sp, sr; float spa, sra, masa, debit, gMin, gMax;

    public void Activeaza()
    {
        if (Activa) return;
        pahar = GetComponent<Pahar>();
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        if (grab != null)
        {
            sp = grab.smoothPosition; sr = grab.smoothRotation; spa = grab.smoothPositionAmount; sra = grab.smoothRotationAmount;
            grab.smoothPosition = true; grab.smoothRotation = true;
            grab.smoothPositionAmount = netezire; grab.smoothRotationAmount = netezire;
        }
        if (rb != null) { masa = rb.mass; rb.mass = masa * factorMasa; }
        if (pahar != null)
        {
            debit = pahar.debitMaxim; gMin = pahar.grosimeMin; gMax = pahar.grosimeMax;
            pahar.debitMaxim = debit * factorDebit;
            pahar.grosimeMin = gMin * factorJet; pahar.grosimeMax = gMax * factorJet;
        }
        ArataCapac(true);
        Activa = true;
    }

    public void Dezactiveaza()
    {
        if (!Activa) return;
        if (grab != null)
        {
            grab.smoothPosition = sp; grab.smoothRotation = sr;
            grab.smoothPositionAmount = spa; grab.smoothRotationAmount = sra;
        }
        if (rb != null) rb.mass = masa;
        if (pahar != null) { pahar.debitMaxim = debit; pahar.grosimeMin = gMin; pahar.grosimeMax = gMax; }
        ArataCapac(false);
        Activa = false;
    }

    void OnDisable() => Dezactiveaza();

    // Capacul: un disc colorat peste gură, cu o deschidere mică (un punct închis la culoare) spre margine.
    void ArataCapac(bool arata)
    {
        if (!arata) { if (capac != null) capac.SetActive(false); return; }
        if (capac == null && pahar != null && pahar.gura != null)
        {
            float r = Mathf.Max(0.02f, pahar.razaGura * 1.12f);
            Vector3 sus = pahar.AxaSus;
            capac = Disc("Capac (cana adaptata)", pahar.gura.position + sus * 0.004f, sus, r * 2f, 0.008f, culoareCapac);
            var gaura = Disc("Deschidere", pahar.gura.position + sus * 0.009f + Perpendicular(sus) * r * 0.6f, sus, r * 0.45f, 0.002f,
                             new Color(0.08f, 0.10f, 0.12f));
            gaura.transform.SetParent(capac.transform, true);
            capac.transform.SetParent(transform, true);
        }
        if (capac != null) capac.SetActive(true);
    }

    static Vector3 Perpendicular(Vector3 v)
    {
        var p = Vector3.Cross(v, Vector3.forward);
        if (p.sqrMagnitude < 0.01f) p = Vector3.Cross(v, Vector3.right);
        return p.normalized;
    }

    static GameObject Disc(string nume, Vector3 poz, Vector3 sus, float diametru, float grosime, Color c)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = nume;
        var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
        go.transform.SetPositionAndRotation(poz, Quaternion.FromToRotation(Vector3.up, sus));
        go.transform.localScale = new Vector3(diametru, grosime * 0.5f, diametru);   // cilindrul Unity are înălțimea 2
        var rend = go.GetComponent<Renderer>();
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (rend != null && sh != null)
        {
            var m = new Material(sh);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.35f);
            rend.sharedMaterial = m;
        }
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }
}
