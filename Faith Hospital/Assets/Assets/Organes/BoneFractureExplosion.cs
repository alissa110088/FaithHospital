using UnityEngine;

public class BoneFractureExplosion : MonoBehaviour
{
    [Header("Résistance")]
    public int coupsPourCasser = 2;

    [Header("Physique de l'explosion")]
    public float forceExplosion = 320f;
    public float rayonExplosion = 1.2f;
    public float projectionVersHaut = 2.2f; // Projette les morceaux vers la caméra
    public float forceRotation = 25f;

    [Header("Effets Optionnels")]
    public ParticleSystem fxEclatsEtSang;
    public AudioSource audioImpact;
    public AudioClip sonFissure;
    public AudioClip sonExplosion;

    private int coupsActuels = 0;
    private bool estCasse = false;
    private Rigidbody[] morceaux;
    private Collider hitbox;

    void Awake()
    {
        morceaux = GetComponentsInChildren<Rigidbody>();
        hitbox = GetComponent<Collider>();

        // Fige les 13 morceaux au lancement
        foreach (Rigidbody rb in morceaux)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (estCasse || !other.CompareTag("Marteau")) return;
        RecevoirCoup(other.ClosestPoint(transform.position));
    }

    public void RecevoirCoup(Vector3 pointImpact)
    {
        if (estCasse) return;
        coupsActuels++;

        if (fxEclatsEtSang != null)
        {
            fxEclatsEtSang.transform.position = pointImpact;
            fxEclatsEtSang.Play();
        }

        if (coupsActuels < coupsPourCasser)
        {
            // Coup intermédiaire : petit enfoncement avant que ça pète
            if (audioImpact && sonFissure) audioImpact.PlayOneShot(sonFissure);
            transform.localPosition += Vector3.down * 0.012f;
        }
        else
        {
            Exploser(pointImpact);
        }
    }

    private void Exploser(Vector3 pointImpact)
    {
        estCasse = true;
        if (hitbox != null) hitbox.enabled = false;
        if (audioImpact && sonExplosion) audioImpact.PlayOneShot(sonExplosion);

        // Centre décalé légèrement en dessous pour expulser tous les éclats vers l'extérieur
        Vector3 origineExplosion = pointImpact + Vector3.down * 0.2f;

        foreach (Rigidbody rb in morceaux)
        {
            rb.isKinematic = false;
            rb.useGravity = true;

            rb.AddExplosionForce(forceExplosion, origineExplosion, rayonExplosion, projectionVersHaut);
            rb.AddTorque(Random.insideUnitSphere * forceRotation, ForceMode.Impulse);
        }

        Destroy(gameObject, 2.5f); // Supprime les débris après 2.5s
    }
}