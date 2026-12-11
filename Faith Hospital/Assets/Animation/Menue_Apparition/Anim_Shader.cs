using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways] // Permet de voir l'animation même hors mode Play
public class AnimShaderUI : MonoBehaviour
{
    [Range(0f, 1f)]
    public float dissolveAmount = 0f; // Animez cette variable dans la fenêtre Animation

    private RawImage rawImage;
    private Material matInstance;

    void OnEnable()
    {
        rawImage = GetComponent<RawImage>();
        if (rawImage != null && rawImage.material != null)
        {
            matInstance = Instantiate(rawImage.material);
            rawImage.material = matInstance;
        }
    }

    void Update()
    {
        if (matInstance != null)
        {
            // Remplacez "_DissolveAmount" par la Reference exacte de votre propriété
            matInstance.SetFloat("_DissolveAmount", dissolveAmount);
        }
    }
}
