using UnityEngine;

public class BoneFractureExplosion : Organs
{
    [SerializeField] private DrawShape _touch;

    [Header("Physique de l'explosion")] [SerializeField]
    private float forceExplosion = 320f;

    [SerializeField] private float rayonExplosion = 1.2f;
    [SerializeField] private float projectionVersHaut = 2.2f; // Projette les morceaux vers la caméra
    [SerializeField] private float forceRotation = 25f;

    [Header("Effets Optionnels")] [SerializeField]
    private ParticleSystem fxEclatsEtSang;

    [SerializeField] private AudioSource audioImpact;
    [SerializeField] private AudioClip sonFissure;
    [SerializeField] private AudioClip sonExplosion;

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

    protected override void Start()
    {
        base.Start();
        if (_touch != null)
        {
            _animsStep[_touch._state] = (State state, Vector2 pPos, float _hitIndex) => RecevoirCoup(pPos);
            _anims[_touch._state] =  Exploser;
        }
    }

    // private void OnTriggerEnter(Collider other)
    // {
    //     if (estCasse || !other.CompareTag("Marteau")) return;
    //     RecevoirCoup(other.ClosestPoint(transform.position));
    // }

    public void RecevoirCoup(Vector3 pointImpact)
    {
        if (estCasse) return;

        if (fxEclatsEtSang != null)
        {
            fxEclatsEtSang.transform.position = pointImpact;
            fxEclatsEtSang.Play();
        }


        // Coup intermédiaire : petit enfoncement avant que ça pète
        if (audioImpact && sonFissure) audioImpact.PlayOneShot(sonFissure);
        // transform.localPosition += Vector3.down * 0.012f;
        foreach (Rigidbody rb in morceaux)
        {
            rb.gameObject.transform.localPosition += Vector3.down * Random.Range(0.002f, 0.00005f);
        }
        
    }

    private void Exploser()
    {
        Debug.Log("explosion");
        estCasse = true;
        if (hitbox != null) hitbox.enabled = false;
        if (audioImpact && sonExplosion) audioImpact.PlayOneShot(sonExplosion);

        // Centre décalé légèrement en dessous pour expulser tous les éclats vers l'extérieur
        Vector3 origineExplosion = transform.position + Vector3.down * 0.2f;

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