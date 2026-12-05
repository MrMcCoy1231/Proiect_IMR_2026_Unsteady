using UnityEngine;

namespace Unsteady.Audio
{
    /// <summary>
    /// Toate clipurile audio ale proiectului, într-un singur loc.
    /// Asset-ul stă în Assets/Resources/Sunete/BibliotecaSunete.asset (meniul Unsteady → Utilitare → Biblioteca de sunete).
    /// Un slot gol nu strică nimic: sunetul respectiv pur și simplu nu se aude.
    /// Recomandări pentru Quest: clipuri mono, scurte, Load Type „Decompress On Load” pentru cele scurte,
    /// Compression „Vorbis”; buclele (apă, marker, bzzz) trebuie să se repete fără pocnitură la capăt.
    /// </summary>
    [CreateAssetMenu(fileName = "BibliotecaSunete", menuName = "Unsteady/Biblioteca de sunete")]
    public class BibliotecaSunete : ScriptableObject
    {
        [Header("Turnat apă")]
        [Tooltip("Buclă: jetul de apă. Volumul și înălțimea urmăresc debitul.")]
        public AudioClip apaBucla;
        [Tooltip("Stropi când apa lovește masa / podeaua. Se alege unul la întâmplare.")]
        public AudioClip[] stropi;

        [Header("Tastatură și butoane")]
        public AudioClip tasta;
        [Tooltip("Opțional: tastă greșită. Dacă lipsește, se folosește „tasta” mai jos ca ton.")]
        public AudioClip tastaGresita;
        [Tooltip("Click pentru orice buton din panouri.")]
        public AudioClip buton;

        [Header("Tablă")]
        [Tooltip("Buclă: markerul pe tablă. Volumul urmărește viteza vârfului.")]
        public AudioClip markerBucla;

        [Header("Flux")]
        [Tooltip("Stație / probă terminată.")]
        public AudioClip ding;

        [Header("Testează-ți mâna")]
        [Tooltip("Buclă: inelul atinge sârma.")]
        public AudioClip bzzzBucla;

        [Header("Volum general")]
        [Range(0f, 1f)] public float volum = 0.8f;
    }
}
