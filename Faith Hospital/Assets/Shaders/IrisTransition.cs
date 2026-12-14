using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class IrisTransition : MonoBehaviour
{
    public static IrisTransition Instance { get; private set; }

    [Header("Références UI (Enfants de Eye_Pivot)")]
    [SerializeField] private RectTransform eyePivot;
    [SerializeField] private RectTransform irisRect;
    [SerializeField] private RectTransform paupiereHaut;
    [SerializeField] private RectTransform paupiereBas;

    [Header("Matériau Shader (Dissolution d'encre)")]
    [SerializeField] private Material transitionMaterial;
    [SerializeField] private string noisePropertyName = "_NoiseStrength";
    [SerializeField] private float noiseHiddenValue = 3.0f;    // Dissous à 100 % (avec Subtract B = 1.0)
    [SerializeField] private float noiseVisibleValue = 0.0f;   // 100 % net

    [Header("Angles (Horizontal = Meta / Vertical = Opération)")]
    [SerializeField] private float horizontalAngle = 0f;
    [SerializeField] private float verticalAngle = 90f;

    [Header("Réglages Iris")]
    [SerializeField] private float irisOpenScale = 8f;
    [SerializeField] private float irisFramedScale = 1.5f;

    [Header("Réglages Paupières")]
    [SerializeField] private float hautExitY = 1800f;
    [SerializeField] private float hautOpenY = 0f;
    [SerializeField] private float hautClosedY = -340f;
    [SerializeField] private float basExitY = -1800f;
    [SerializeField] private float basOpenY = 0f;
    [SerializeField] private float basClosedY = 300f;

    [Header("Timings des étapes (en secondes)")]
    [SerializeField] private float irisArriveDuration = 0.50f;
    [SerializeField] private float eyelidCloseDuration = 0.35f;
    [SerializeField] private float pauseBeforeRotate = 0.08f;
    [SerializeField] private float rotateInBlackDuration = 0.35f;
    [SerializeField] private float pauseAfterRotate = 0.08f;
    [SerializeField] private float eyelidOpenDuration = 0.35f;
    [SerializeField] private float irisExitDuration = 0.50f;
    [SerializeField] private float eyelidLeadTime = 0.08f;

    [Header("Courbes d'animation")]
    [SerializeField] private AnimationCurve irisMoveCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private AnimationCurve eyelidCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private AnimationCurve rotationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private Image irisImage;
    private Image hautImage;
    private Image basImage;
    private Material runtimeMaterial;
    private Coroutine activeRoutine;
    private int noisePropID;
    private bool isClosed = false;
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(Instance.gameObject);
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        noisePropID = Shader.PropertyToID(noisePropertyName);

        if (irisRect != null) irisImage = irisRect.GetComponent<Image>();
        if (paupiereHaut != null) hautImage = paupiereHaut.GetComponent<Image>();
        if (paupiereBas != null) basImage = paupiereBas.GetComponent<Image>();

        // Création d'une instance mémoire dédiée du matériau pour le runtime
        if (transitionMaterial != null)
        {
            runtimeMaterial = new Material(transitionMaterial);
            if (irisImage != null) irisImage.material = runtimeMaterial;
            if (hautImage != null) hautImage.material = runtimeMaterial;
            if (basImage != null) basImage.material = runtimeMaterial;
        }

        SetInstantState(irisOpenScale, horizontalAngle, hautExitY, basExitY, noiseHiddenValue);
        if (eyePivot != null) eyePivot.gameObject.SetActive(false);
        
        InitializeEyesClosed();
    }

    public void InitializeEyesClosed()
    {
        isClosed = true;

        SetInstantState(
            irisFramedScale,
            verticalAngle,
            hautClosedY,
            basClosedY,
            noiseVisibleValue
        );

        eyePivot.gameObject.SetActive(true);
    }
    public IEnumerator TransitionToOperation()
    {
        yield return StartCoroutine(StartTransition(horizontalAngle, verticalAngle, null));
    }

    public IEnumerator TransitionToMetaGame()
    {
        yield return StartCoroutine(StartTransition(verticalAngle, horizontalAngle, null));
    }

    public void TransitionWithAction(bool toOperation, Action onMidpointAction)
    {
        float startAngle = toOperation ? horizontalAngle : verticalAngle;
        float endAngle = toOperation ? verticalAngle : horizontalAngle;

        StartCoroutine(StartTransition(startAngle, endAngle, () =>
        {
            onMidpointAction?.Invoke();
            return null;
        }));
    }

    private IEnumerator StartTransition(float startAngle, float endAngle, Func<AsyncOperation> midAction)
    {
        if (activeRoutine != null) yield break;

        activeRoutine = StartCoroutine(TransitionRoutine(startAngle, endAngle, midAction));

        yield return activeRoutine;

        activeRoutine = null;
    }

    private IEnumerator TransitionRoutine(float startAngle, float endAngle, Func<AsyncOperation> midAction = null)
    {
        eyePivot.gameObject.SetActive(true);

        // État initial : hors-champ ET complètement dissous par le bruit
        SetInstantState(irisOpenScale, startAngle, hautExitY, basExitY, noiseHiddenValue);

        // 1. APPARITION : L'œil se matérialise par taches d'encre tout en cadrant l'écran
        yield return AnimateArrive(irisArriveDuration);

        // 2. FERMETURE : Les paupières se ferment complètement
        yield return AnimateEyelids(hautOpenY, hautClosedY, basOpenY, basClosedY, eyelidCloseDuration);

        if (pauseBeforeRotate > 0f)
            yield return new WaitForSecondsRealtime(pauseBeforeRotate);

        // 3. ROTATION DANS LE NOIR : Pivot 0° <-> 90° + changement de scène
        if (midAction != null)
        {
            AsyncOperation asyncLoad = midAction?.Invoke();
            yield return AnimateRotation(startAngle, endAngle, rotateInBlackDuration);

            if (asyncLoad != null)
            {
                while (!asyncLoad.isDone)
                    yield return null;
            }
        }

        if (pauseAfterRotate > 0f)
            yield return new WaitForSecondsRealtime(pauseAfterRotate);

        isClosed = true;  
    }

    public IEnumerator OpenEyes(bool toOperation)
    {
        while (activeRoutine != null && !isClosed)
            yield return null;

        if (!isClosed)
        {
            activeRoutine = null;
            if (eyePivot != null) eyePivot.gameObject.SetActive(false);
            yield break;
        }

        yield return StartCoroutine(AnimateEyelids(hautClosedY, hautOpenY, basClosedY, basOpenY, eyelidOpenDuration));

        yield return StartCoroutine(AnimateExit(irisExitDuration));

        float endAngle = toOperation ? verticalAngle : horizontalAngle;
        SetInstantState(irisOpenScale, endAngle, hautExitY, basExitY, noiseHiddenValue);
        eyePivot.gameObject.SetActive(false);

        isClosed = false;      
        activeRoutine = null;
    }
    
    private IEnumerator AnimateArrive(float duration)
    {
        float lead = Mathf.Clamp(eyelidLeadTime, 0f, duration * 0.5f);
        float eyelidDur = Mathf.Max(0.01f, duration - lead);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float tIris = irisMoveCurve.Evaluate(Mathf.Clamp01(elapsed / duration));
            float scale = Mathf.Lerp(irisOpenScale, irisFramedScale, tIris);
            irisRect.localScale = new Vector3(scale, scale, 1f);

            SetNoiseStrength(Mathf.Lerp(noiseHiddenValue, noiseVisibleValue, tIris));

            float tEyelidRaw = Mathf.Clamp01((elapsed - lead) / eyelidDur);
            float tEyelid = irisMoveCurve.Evaluate(tEyelidRaw);
            SetAnchoredPosY(paupiereHaut, Mathf.Lerp(hautExitY, hautOpenY, tEyelid));
            SetAnchoredPosY(paupiereBas, Mathf.Lerp(basExitY, basOpenY, tEyelid));

            yield return null;
        }

        irisRect.localScale = new Vector3(irisFramedScale, irisFramedScale, 1f);
        SetNoiseStrength(noiseVisibleValue);
        SetAnchoredPosY(paupiereHaut, hautOpenY);
        SetAnchoredPosY(paupiereBas, basOpenY);
    }

    private IEnumerator AnimateExit(float duration)
    {
        float lead = Mathf.Clamp(eyelidLeadTime, 0f, duration * 0.5f);
        float irisDur = Mathf.Max(0.01f, duration - lead);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float tEyelidRaw = Mathf.Clamp01(elapsed / duration);
            float tEyelid = irisMoveCurve.Evaluate(tEyelidRaw);
            SetAnchoredPosY(paupiereHaut, Mathf.Lerp(hautOpenY, hautExitY, tEyelid));
            SetAnchoredPosY(paupiereBas, Mathf.Lerp(basOpenY, basExitY, tEyelid));

            float tIrisRaw = Mathf.Clamp01((elapsed - lead) / irisDur);
            float tIris = irisMoveCurve.Evaluate(tIrisRaw);
            float scale = Mathf.Lerp(irisFramedScale, irisOpenScale, tIris);
            irisRect.localScale = new Vector3(scale, scale, 1f);

            SetNoiseStrength(Mathf.Lerp(noiseVisibleValue, noiseHiddenValue, tIris));

            yield return null;
        }

        irisRect.localScale = new Vector3(irisOpenScale, irisOpenScale, 1f);
        SetNoiseStrength(noiseHiddenValue);
        SetAnchoredPosY(paupiereHaut, hautExitY);
        SetAnchoredPosY(paupiereBas, basExitY);
    }

    private IEnumerator AnimateEyelids(float fromHaut, float toHaut, float fromBas, float toBas, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = eyelidCurve.Evaluate(Mathf.Clamp01(elapsed / duration));

            SetAnchoredPosY(paupiereHaut, Mathf.Lerp(fromHaut, toHaut, t));
            SetAnchoredPosY(paupiereBas, Mathf.Lerp(fromBas, toBas, t));
            yield return null;
        }

        SetAnchoredPosY(paupiereHaut, toHaut);
        SetAnchoredPosY(paupiereBas, toBas);
    }

    private IEnumerator AnimateRotation(float fromAngle, float toAngle, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = rotationCurve.Evaluate(Mathf.Clamp01(elapsed / duration));
            float angle = Mathf.LerpAngle(fromAngle, toAngle, t);
            eyePivot.localRotation = Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }
        eyePivot.localRotation = Quaternion.Euler(0f, 0f, toAngle);
    }

    private void SetInstantState(float scale, float angle, float yHaut, float yBas, float noise)
    {
        irisRect.localScale = new Vector3(scale, scale, 1f);
        eyePivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        SetAnchoredPosY(paupiereHaut, yHaut);
        SetAnchoredPosY(paupiereBas, yBas);
        SetNoiseStrength(noise);
    }

    private void SetNoiseStrength(float value)
    {
        if (runtimeMaterial != null)
            runtimeMaterial.SetFloat(noisePropID, value);

        if (irisImage != null) irisImage.SetMaterialDirty();
        if (hautImage != null) hautImage.SetMaterialDirty();
        if (basImage != null) basImage.SetMaterialDirty();
    }

    private void SetAnchoredPosY(RectTransform rect, float y)
    {
        Vector2 pos = rect.anchoredPosition;
        pos.y = y;
        rect.anchoredPosition = pos;
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
    }

    [ContextMenu("Test : Meta (Horizontal) -> Opération (Vertical)")]
    private void TestToOperation()
    {
        if (!Application.isPlaying) return;
        TransitionWithAction(true, () => Debug.Log("Passage en mode Opération (Vertical) !"));
    }

    [ContextMenu("Test : Opération (Vertical) -> Meta (Horizontal)")]
    private void TestToMeta()
    {
        if (!Application.isPlaying) return;
        TransitionWithAction(false, () => Debug.Log("Retour en mode Meta-game (Horizontal) !"));
    }
}