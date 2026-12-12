using System.Collections.Generic;
using UnityEngine;

public class Bodies : MonoBehaviour
{
    public GameObject[] bodies;
    [HideInInspector] public List<Animator> animatorsBodies;
    
    public static Bodies Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        foreach (GameObject body in bodies)
        {
            animatorsBodies.Add(body.GetComponent<Animator>());
        }
    }
}
