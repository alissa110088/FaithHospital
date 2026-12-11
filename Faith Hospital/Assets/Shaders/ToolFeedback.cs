using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class ToolFeedback : MonoBehaviour
{
    public enum ToolState
    {
        None,       // Repos : posé sur le plateau
        Suggested,  // À sélectionner : s'illumine + silhouette rouge sang qui pulse
        Selected    // Sélectionné : soulevé, agrandi + silhouette noire nette
    }

    [Header("Matériau de silhouette (M_Tool_BloodOutline)")]
    [SerializeField] private Material silhouetteMaterial;

    [Header("État : Repos (None)")]
    [SerializeField] private Color idleToolTint = new Color(0.72f, 0.70f, 0.68f, 1f);
    [SerializeField] private bool showShadowWhenIdle = false;
    [SerializeField] private Color idleShadowColor = Color.black; // #000000
    [SerializeField] private Vector3 idleShadowOffset = new Vector3(0.06f, -0.06f, 0f);

    [Header("État : À sélectionner (Suggested - Sang)")]
    [SerializeField] private Color suggestedSilhouetteColor = new Color(91f / 255f, 7f / 255f, 7f / 255f, 1f); // #5B0707
    [SerializeField] private Vector3 suggestedShadowOffset = new Vector3(-0.31f, -0.52f, -0.23f);
    [SerializeField] private float suggestedSilhouetteScale = 0.95f;
    [SerializeField] private float suggestedPulseSpeed = 5.5f;
    [SerializeField] private float suggestedPulseAmount = 0.05f;
    [SerializeField] private float suggestedWobbleAngle = 2.5f;
    [SerializeField] private Vector3 suggestedLiftOffset = new Vector3(0f, 0.12f, 0f);

    [Header("État : Sélectionné (Selected - En main)")]
    [SerializeField] private Color selectedSilhouetteColor = Color.black; // #000000
    [SerializeField] private Vector3 selectedShadowOffset = new Vector3(-0.32f, 0.59f, -2.42f);
    [SerializeField] private float selectedSilhouetteScale = 1.06f;
    [SerializeField] private float selectedScaleMultiplier = 1.22f;
    [SerializeField] private Vector3 selectedLiftOffset = new Vector3(0f, 0.6f, 0f);

    [Header("Réglages généraux")]
    [SerializeField] private float transitionSpeed = 12f;
    [SerializeField] private ToolState currentState = ToolState.None;

    private SpriteRenderer toolRenderer;
    private SpriteRenderer silhouetteRenderer;
    private Material runtimeMat;

    private Vector3 initialLocalPos;
    private Vector3 initialLocalScale;
    private Quaternion initialLocalRot;
    private Color currentSilhouetteColor;

    private static readonly int OutlineColorID = Shader.PropertyToID("_OutlineColor");

    private void Awake()
    {
        toolRenderer = GetComponent<SpriteRenderer>();
        initialLocalPos = transform.localPosition;
        initialLocalScale = transform.localScale;
        initialLocalRot = transform.localRotation;

        CreateSilhouetteChild();
        currentSilhouetteColor = idleShadowColor;
    }

    private void CreateSilhouetteChild()
    {
        GameObject child = new GameObject("Silhouette_Auto");
        child.transform.SetParent(transform, false);
        child.transform.localPosition = idleShadowOffset;
        child.transform.localScale = Vector3.one;

        silhouetteRenderer = child.AddComponent<SpriteRenderer>();
        SyncSilhouetteSprite();

        if (silhouetteMaterial != null)
        {
            runtimeMat = new Material(silhouetteMaterial);
            silhouetteRenderer.material = runtimeMat;
        }
    }

    private void SyncSilhouetteSprite()
    {
        if (silhouetteRenderer == null || toolRenderer == null) return;
        silhouetteRenderer.sprite = toolRenderer.sprite;
        silhouetteRenderer.flipX = toolRenderer.flipX;
        silhouetteRenderer.flipY = toolRenderer.flipY;
        silhouetteRenderer.sortingLayerID = toolRenderer.sortingLayerID;
        silhouetteRenderer.sortingOrder = toolRenderer.sortingOrder - 1;
    }

    private void Update()
    {
        SyncSilhouetteSprite();

        Vector3 targetPos = initialLocalPos;
        Vector3 targetScale = initialLocalScale;
        Quaternion targetRot = initialLocalRot;
        Color targetToolTint = idleToolTint;

        Color targetSilColor = idleShadowColor;
        Vector3 targetSilOffset = idleShadowOffset;
        float targetSilScale = 1f;

        if (currentState == ToolState.Suggested)
        {
            float beat = (Mathf.Sin(Time.time * suggestedPulseSpeed) + 1f) * 0.5f;

            targetToolTint = Color.white;
            targetPos += suggestedLiftOffset;
            targetScale *= 1.04f + (beat * suggestedPulseAmount);

            float wobble = Mathf.Sin(Time.time * suggestedPulseSpeed * 1.3f) * suggestedWobbleAngle;
            targetRot = initialLocalRot * Quaternion.Euler(0f, 0f, wobble);

            targetSilColor = suggestedSilhouetteColor;
            targetSilOffset = suggestedShadowOffset * (1f + beat * 0.8f);
            targetSilScale = suggestedSilhouetteScale + (beat * 0.05f);
        }
        else if (currentState == ToolState.Selected)
        {
            targetToolTint = Color.white;
            targetPos += selectedLiftOffset;
            targetScale *= selectedScaleMultiplier;

            targetSilColor = selectedSilhouetteColor;
            targetSilOffset = selectedShadowOffset;
            targetSilScale = selectedSilhouetteScale;
        }

        float t = Time.deltaTime * transitionSpeed;

        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, t);
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, t);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, t);
        toolRenderer.color = Color.Lerp(toolRenderer.color, targetToolTint, t);

        if (silhouetteRenderer != null)
        {
            silhouetteRenderer.enabled = showShadowWhenIdle || currentState != ToolState.None;
            silhouetteRenderer.transform.localPosition = Vector3.Lerp(
                silhouetteRenderer.transform.localPosition, targetSilOffset, t);
            silhouetteRenderer.transform.localScale = Vector3.Lerp(
                silhouetteRenderer.transform.localScale, Vector3.one * targetSilScale, t);
        }

        if (runtimeMat != null)
        {
            currentSilhouetteColor = Color.Lerp(currentSilhouetteColor, targetSilColor, t);
            runtimeMat.SetColor(OutlineColorID, currentSilhouetteColor);
        }
    }

    public void SetState(ToolState newState) => currentState = newState;
    public void SetNormal() => SetState(ToolState.None);
    public void SetSuggested() => SetState(ToolState.Suggested);
    public void SetSelected() => SetState(ToolState.Selected);

    private void OnDestroy()
    {
        if (runtimeMat != null)
            Destroy(runtimeMat);
    }

    [ContextMenu("Test : Repos (None)")]
    private void TestNone() => SetNormal();

    [ContextMenu("Test : À sélectionner (Suggested - Sang)")]
    private void TestSuggested() => SetSuggested();

    [ContextMenu("Test : Sélectionné (Selected - En main)")]
    private void TestSelected() => SetSelected();
}