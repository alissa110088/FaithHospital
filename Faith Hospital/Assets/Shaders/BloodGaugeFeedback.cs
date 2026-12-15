using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class BloodGaugeFeedback : MonoBehaviour
{
    [Header("Noms des propriétés dans M_BloodJauge")]
    [SerializeField] private string fillProperty = "_FillAmount";
    [SerializeField] private string colorProperty = "_BloodColor";
    [SerializeField] private string waveSpeedProperty = "_WaveSpeed";
    [SerializeField] private string waveAmpProperty = "_WaveAmplitude";

    [Header("Références Os & Crâne")]
    [Tooltip("Glisser colones")]
    [SerializeField] private RectTransform boneFrameRect;
    [Tooltip("Glisser crane (enfant direct de UI barre de sang)")]
    [SerializeField] private RectTransform skullRect;

    [Header("1. Animation d'apparition (Crâne + Vertèbres articulées)")]
    [SerializeField] private bool playAppearOnEnable = true;
    [SerializeField] private float appearDuration = 3f;
    [Tooltip("Position Y de départ de crane (correspond directement au Pos Y de crane en bas de la jauge)")]
    [SerializeField] private float skullStartPosY = -500f;
    [SerializeField] private float skullPopScale = 3f;
    [Tooltip("Légère montée au-dessus de la position finale avant verrouillage")]
    [SerializeField] private float skullTopOvershoot = 50f;
    [Range(2, 12)]
    [SerializeField] private int vertebraSegments = 10;
    [Tooltip("Écartement horizontal de chaque vertèbre quand le crâne passe devant")]
    [SerializeField] private float vertebraFlareX = 1.1f;
    [Tooltip("Retard du remplissage du sang rouge par rapport à la montée du crâne (0 = en même temps, 0.35 = juste après)")]
    [Range(0f, 0.75f)]
    [SerializeField] private float bloodFillDelay = 0.35f;
    [SerializeField] private float appearWaveBoost = 3.2f;

    [Header("2. Détection Dégâts vs Saignement passif")]
    [Tooltip("Chute minimale instantanée pour déclencher l'effet de coup (ignore la baisse lente du temps)")]
    [SerializeField] private float instantDamageThreshold = 0.025f;

    [Header("3. Effets d'impact (Quand le joueur fait une erreur)")]
    [SerializeField] private Color damageFlashColor = new Color(1.00f, 0.96f, 0.88f, 1f);
    [SerializeField] private float flashDuration = 1.5f;
    [SerializeField] private float hitWaveAmplitude = 0.038f;
    [SerializeField] private float hitWaveSpeed = 5.5f;
    [SerializeField] private float waveSettleSpeed = 4.5f;
    [SerializeField] private float shakeDuration = 2f;
    [SerializeField] private float shakeIntensity = 5f;
    [SerializeField] private float shakeTiltAngle = 2.5f;

    [Header("3b. Réaction amplifiée du crâne aux dégâts")]
    [SerializeField] private float hitSkullPopScale = 1.32f;
    [SerializeField] private float hitSkullShakeMultiplier = 2.2f;
    [SerializeField] private float hitSkullTiltAngle = 12f;

    [Header("4. Tension vie critique")]
    [Range(0.05f, 0.8f)]
    [SerializeField] private float lowHealthThreshold = 0.5f;
    [SerializeField] private Color criticalDarkColor = new Color(0.36f, 0.03f, 0.03f, 1f);
    [SerializeField] private float criticalPulseSpeed = 6.5f;
    [SerializeField] private float criticalWaveMultiplier = 1.8f;

    private Image bloodImage;
    private Image boneImage;
    private RectTransform rectTransform;
    private Material sharedMatAsset;
    private Material runtimeMat;

    private readonly List<RectTransform> sliceRects = new List<RectTransform>();
    private readonly List<Sprite> generatedSprites = new List<Sprite>();

    private Image.Type initialBloodImageType;
    private Image.Type initialBoneImageType;

    private int fillID;
    private int colorID;
    private int waveSpeedID;
    private int waveAmpID;

    private Color baseBloodColor;
    private float baseWaveSpeed;
    private float baseWaveAmp;

    private Vector2 initialAnchoredPos;
    private Vector3 initialLocalScale;
    private Quaternion initialLocalRot;
    private Vector2 initialSkullPos;
    private Vector3 initialSkullScale;
    private Quaternion initialSkullRot;
    private bool baseTransformCaptured;

    private float realFill = 1f;
    private float lastWrittenFill = 1f;
    private float appearFillMultiplier = 1f;

    private float currentWaveAmp;
    private float currentWaveSpeed;
    private float flashTimer;

    private Coroutine appearRoutine;
    private Coroutine shakeRoutine;
    private Coroutine testDrainRoutine;

    private void Awake()
    {
        bloodImage = GetComponent<Image>();
        rectTransform = GetComponent<RectTransform>();
        initialBloodImageType = bloodImage.type;

        if (boneFrameRect != null)
        {
            boneImage = boneFrameRect.GetComponent<Image>();
            if (boneImage == null)
                boneImage = boneFrameRect.GetComponentInChildren<Image>(true);

            if (boneImage != null)
                initialBoneImageType = boneImage.type;
        }

        fillID = Shader.PropertyToID(fillProperty);
        colorID = Shader.PropertyToID(colorProperty);
        waveSpeedID = Shader.PropertyToID(waveSpeedProperty);
        waveAmpID = Shader.PropertyToID(waveAmpProperty);

        CaptureInitialTransform();
        BuildArticulatedSpine();
        InitRuntimeMaterial();
    }

    private void CaptureInitialTransform()
    {
        if (baseTransformCaptured) return;
        initialAnchoredPos = rectTransform.anchoredPosition;
        initialLocalScale = rectTransform.localScale;
        initialLocalRot = rectTransform.localRotation;

        if (skullRect != null)
        {
            initialSkullPos = skullRect.anchoredPosition;
            initialSkullScale = skullRect.localScale;
            initialSkullRot = skullRect.localRotation;
        }

        baseTransformCaptured = true;
    }

    private void BuildArticulatedSpine()
    {
        if (boneImage == null || boneImage.sprite == null) return;

        Sprite srcSprite = boneImage.sprite;
        if (srcSprite.packed || vertebraSegments <= 1) return;

        Rect srcRect = srcSprite.rect;
        float sliceHeight = srcRect.height / vertebraSegments;

        for (int i = 0; i < vertebraSegments; i++)
        {
            float sliceY = srcRect.y + srcRect.height - (i + 1) * sliceHeight;
            Rect subRect = new Rect(srcRect.x, sliceY, srcRect.width, sliceHeight);

            Sprite subSprite = Sprite.Create(
                srcSprite.texture,
                subRect,
                new Vector2(0.5f, 0f),
                srcSprite.pixelsPerUnit,
                0,
                SpriteMeshType.FullRect
            );
            generatedSprites.Add(subSprite);

            GameObject segObj = new GameObject($"Vertebra_{i + 1}", typeof(RectTransform), typeof(Image));
            segObj.transform.SetParent(boneImage.transform, false);

            float yTop = 1f - (float)i / vertebraSegments;
            float yBot = 1f - (float)(i + 1) / vertebraSegments;

            RectTransform segRect = segObj.GetComponent<RectTransform>();
            segRect.anchorMin = new Vector2(0f, yBot);
            segRect.anchorMax = new Vector2(1f, yTop);
            segRect.pivot = new Vector2(0.5f, 0f);
            segRect.offsetMin = Vector2.zero;
            segRect.offsetMax = Vector2.zero;

            Image segImg = segObj.GetComponent<Image>();
            segImg.sprite = subSprite;
            segImg.color = boneImage.color;
            segImg.material = boneImage.material;
            segImg.raycastTarget = false;

            sliceRects.Add(segRect);
        }

        boneImage.enabled = false;
    }

    private void InitRuntimeMaterial()
    {
        if (bloodImage.material == null) return;

        sharedMatAsset = bloodImage.material;
        runtimeMat = new Material(sharedMatAsset);
        bloodImage.material = runtimeMat;

        if (runtimeMat.HasProperty(fillID))
            realFill = runtimeMat.GetFloat(fillID);

        baseBloodColor = runtimeMat.HasProperty(colorID)
            ? runtimeMat.GetColor(colorID)
            : new Color(0.85f, 0.08f, 0.08f, 1f);

        baseWaveSpeed = runtimeMat.HasProperty(waveSpeedID) ? runtimeMat.GetFloat(waveSpeedID) : 1.6f;
        baseWaveAmp = runtimeMat.HasProperty(waveAmpID) ? runtimeMat.GetFloat(waveAmpID) : 0.009f;

        currentWaveSpeed = baseWaveSpeed;
        currentWaveAmp = baseWaveAmp;
        lastWrittenFill = realFill;
    }

    private void OnEnable()
    {
        CaptureInitialTransform();
        if (playAppearOnEnable)
            PlayAppearAnimation();
    }

    private void OnDisable()
    {
        RestoreBaseState();
    }

    private void RestoreBaseState()
    {
        if (!baseTransformCaptured) return;

        rectTransform.anchoredPosition = initialAnchoredPos;
        rectTransform.localScale = initialLocalScale;
        rectTransform.localRotation = initialLocalRot;

        bloodImage.type = initialBloodImageType;
        bloodImage.fillAmount = 1f;
        appearFillMultiplier = 1f;

        if (sliceRects.Count > 0)
        {
            for (int i = 0; i < sliceRects.Count; i++)
            {
                if (sliceRects[i] != null)
                    sliceRects[i].localScale = Vector3.one;
            }
        }
        else if (boneImage != null)
        {
            boneImage.type = initialBoneImageType;
            boneImage.fillAmount = 1f;
        }

        if (skullRect != null)
        {
            skullRect.anchoredPosition = initialSkullPos;
            skullRect.localScale = initialSkullScale;
            skullRect.localRotation = initialSkullRot;
        }
    }

    private void Update()
    {
        if (runtimeMat == null) return;

        // 1. Détection si un script externe (GP) modifie _FillAmount
        float externalFill = ReadExternalFill();
        if (!Mathf.Approximately(externalFill, realFill))
        {
            float drop = realFill - externalFill;
            if (drop >= instantDamageThreshold)
            {
                PlayDamageFeedback();
            }
            realFill = externalFill;
        }

        // 2. Calcul des cibles de vagues (Calme vs Critique)
        float targetWaveAmp = baseWaveAmp;
        float targetWaveSpeed = baseWaveSpeed;
        Color targetColor = baseBloodColor;

        if (realFill > 0f && realFill <= lowHealthThreshold)
        {
            float urgency = 1f - (realFill / lowHealthThreshold);
            float pulse = (Mathf.Sin(Time.unscaledTime * criticalPulseSpeed) + 1f) * 0.5f;

            targetColor = Color.Lerp(baseBloodColor, criticalDarkColor, pulse * (0.5f + 0.5f * urgency));
            targetWaveAmp = baseWaveAmp * Mathf.Lerp(1f, criticalWaveMultiplier, urgency);
            targetWaveSpeed = baseWaveSpeed * Mathf.Lerp(1f, 1.5f, urgency);
        }

        float settleT = Time.unscaledDeltaTime * waveSettleSpeed;
        currentWaveAmp = Mathf.Lerp(currentWaveAmp, targetWaveAmp, settleT);
        currentWaveSpeed = Mathf.Lerp(currentWaveSpeed, targetWaveSpeed, settleT);

        // 3. Application des valeurs au shader de sang
        float displayedFill = Mathf.Clamp01(realFill * appearFillMultiplier);
        if (runtimeMat.HasProperty(fillID))
            runtimeMat.SetFloat(fillID, displayedFill);
        lastWrittenFill = displayedFill;

        if (runtimeMat.HasProperty(waveAmpID))
            runtimeMat.SetFloat(waveAmpID, currentWaveAmp);

        if (runtimeMat.HasProperty(waveSpeedID))
            runtimeMat.SetFloat(waveSpeedID, currentWaveSpeed);

        if (runtimeMat.HasProperty(colorID))
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.unscaledDeltaTime;
                float flashT = Mathf.Clamp01(flashTimer / Mathf.Max(0.01f, flashDuration));
                runtimeMat.SetColor(colorID, Color.Lerp(targetColor, damageFlashColor, flashT));
            }
            else
            {
                runtimeMat.SetColor(colorID, targetColor);
            }
        }
    }

    private float ReadExternalFill()
    {
        if (runtimeMat != null && runtimeMat.HasProperty(fillID))
        {
            float matVal = runtimeMat.GetFloat(fillID);
            if (!Mathf.Approximately(matVal, lastWrittenFill))
                return matVal;
        }

        if (sharedMatAsset != null && sharedMatAsset.HasProperty(fillID))
        {
            float sharedVal = sharedMatAsset.GetFloat(fillID);
            if (!Mathf.Approximately(sharedVal, realFill) && !Mathf.Approximately(sharedVal, 1f))
                return sharedVal;
        }

        return realFill;
    }

    // --- Méthodes publiques pour le gameplay ---

    public void PlayAppearAnimation()
    {
        if (!gameObject.activeInHierarchy) return;
        if (appearRoutine != null) StopCoroutine(appearRoutine);
        appearRoutine = StartCoroutine(AppearRiseCoroutine());
    }

    public float GetFillValue()
    {
        return realFill;
    }

    public void PlayDamageFeedback()
    {
        flashTimer = flashDuration;
        currentWaveAmp = Mathf.Max(currentWaveAmp, hitWaveAmplitude);
        currentWaveSpeed = Mathf.Max(currentWaveSpeed, hitWaveSpeed);

        if (!gameObject.activeInHierarchy) return;
        if (shakeRoutine != null) StopCoroutine(shakeRoutine);
        shakeRoutine = StartCoroutine(ShakeCoroutine());
    }

    public void SetBloodNormalized(float normalized01)
    {
        normalized01 = Mathf.Clamp01(normalized01);
        float drop = realFill - normalized01;
        realFill = normalized01;

        if (drop >= instantDamageThreshold)
            PlayDamageFeedback();
    }

    private IEnumerator AppearRiseCoroutine()
    {
        RestoreBaseState();
        Canvas.ForceUpdateCanvases();

        bloodImage.type = Image.Type.Filled;
        bloodImage.fillMethod = Image.FillMethod.Vertical;
        bloodImage.fillOrigin = (int)Image.OriginVertical.Bottom;
        bloodImage.fillAmount = 0f;
        appearFillMultiplier = 0f;

        if (sliceRects.Count > 0)
        {
            for (int i = 0; i < sliceRects.Count; i++)
                sliceRects[i].localScale = new Vector3(0.3f, 0f, 1f);
        }
        else if (boneImage != null)
        {
            boneImage.type = Image.Type.Filled;
            boneImage.fillMethod = Image.FillMethod.Vertical;
            boneImage.fillOrigin = (int)Image.OriginVertical.Bottom;
            boneImage.fillAmount = 0f;
        }

        currentWaveAmp = baseWaveAmp * appearWaveBoost;
        currentWaveSpeed = baseWaveSpeed * 2.5f;

        float skullEndPosY = skullRect != null ? initialSkullPos.y : rectTransform.rect.yMax;
        float startPosY = skullStartPosY;

        if (skullRect != null)
        {
            skullRect.anchoredPosition = new Vector2(initialSkullPos.x, startPosY);
            skullRect.localScale = Vector3.zero;
        }

        float totalTime = Mathf.Max(0.45f, appearDuration);
        float popTime = Mathf.Clamp(totalTime * 0.22f, 0.22f, 0.42f);
        float riseStartTime = popTime * 0.65f;
        // Le crâne et l'os finissent de monter un peu avant la fin pour laisser le sang terminer son remplissage
        float riseEndTime = totalTime * Mathf.Lerp(1f, 0.84f, Mathf.Clamp01(bloodFillDelay * 2f));
        float riseTime = Mathf.Max(0.25f, riseEndTime - riseStartTime);

        float elapsed = 0f;
        while (elapsed < totalTime)
        {
            elapsed += Time.unscaledDeltaTime;

            // 1. Pop d'apparition du crâne tout en bas
            float popT = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, popTime));
            float skullScaleMult = EvaluateSpring(popT, 0f, skullPopScale, 1f);
            float skullTilt = Mathf.Sin(popT * Mathf.PI) * -9f * (1f - popT);

            // 2. Ascension régulière du crâne de bas en haut
            float riseT = Mathf.Clamp01((elapsed - riseStartTime) / riseTime);
            float currentPosY = EvaluateRisePosition(riseT, startPosY, skullEndPosY + skullTopOvershoot, skullEndPosY);

            if (skullRect != null)
            {
                skullRect.anchoredPosition = new Vector2(initialSkullPos.x, currentPosY);
                skullRect.localScale = initialSkullScale * skullScaleMult;
                skullRect.localRotation = initialSkullRot * Quaternion.Euler(0f, 0f, skullTilt);
            }

            // 3. Dévoilement du tube sombre et des vertèbres sous le crâne
            float revealProgress = Mathf.Clamp01(Mathf.InverseLerp(startPosY, skullEndPosY, currentPosY) * Mathf.Clamp01(popT * 1.4f));
            bloodImage.fillAmount = revealProgress;

            if (sliceRects.Count > 0)
            {
                int count = sliceRects.Count;
                float segSpan = 1f / count;
                float springTail = segSpan * 0.85f;

                for (int i = 0; i < count; i++)
                {
                    int indexFromBottom = (count - 1) - i;
                    float segStart = indexFromBottom * segSpan;
                    float segEnd = segStart + segSpan + springTail;

                    float segT = Mathf.InverseLerp(segStart, segEnd, revealProgress);
                    if (segT <= 0f)
                    {
                        sliceRects[i].localScale = new Vector3(0.3f, 0f, 1f);
                    }
                    else
                    {
                        float segScaleY = EvaluateSpring(segT, 0f, 1.12f, 1f);
                        float segScaleX = EvaluateSpring(segT, 0.30f, vertebraFlareX, 1f);
                        sliceRects[i].localScale = new Vector3(segScaleX, segScaleY, 1f);
                    }
                }
            }
            else if (boneImage != null)
            {
                boneImage.fillAmount = revealProgress;
            }

            // 4. Montée décalée du liquide rouge à l'intérieur du tube déjà déployé
            float bloodStartTime = totalTime * bloodFillDelay;
            float bloodT = Mathf.Clamp01((elapsed - bloodStartTime) / Mathf.Max(0.1f, totalTime - bloodStartTime));
            appearFillMultiplier = Mathf.SmoothStep(0f, 1f, bloodT);

            yield return null;
        }

        RestoreBaseState();
        appearRoutine = null;
    }

    private static float EvaluateRisePosition(float t, float startY, float overshootY, float endY)
    {
        if (t <= 0f) return startY;
        if (t >= 1f) return endY;

        if (t < 0.84f)
        {
            float p = t / 0.84f;
            float smooth = Mathf.SmoothStep(0f, 1f, p);
            return Mathf.Lerp(startY, overshootY, smooth);
        }
        else
        {
            float p = (t - 0.84f) / 0.16f;
            return Mathf.Lerp(overshootY, endY, Mathf.SmoothStep(0f, 1f, p));
        }
    }

    private static float EvaluateSpring(float t, float startVal, float overshootVal, float endVal)
    {
        if (t <= 0f) return startVal;
        if (t >= 1f) return endVal;

        if (t < 0.60f)
        {
            float p = t / 0.60f;
            float easeOut = 1f - Mathf.Pow(1f - p, 2.5f);
            return Mathf.Lerp(startVal, overshootVal, easeOut);
        }
        else
        {
            float p = (t - 0.60f) / 0.40f;
            return Mathf.Lerp(overshootVal, endVal, Mathf.SmoothStep(0f, 1f, p));
        }
    }

    private IEnumerator ShakeCoroutine()
    {
        float elapsed = 0f;
        float skullPopTime = Mathf.Min(0.35f, shakeDuration * 0.45f);

        while (elapsed < shakeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = elapsed / Mathf.Max(0.01f, shakeDuration);
            float damper = 1f - progress;

            // Secousse globale de la jauge
            float offsetX = (Mathf.PerlinNoise(Time.unscaledTime * 60f, 0f) * 2f - 1f) * shakeIntensity * damper;
            float offsetY = (Mathf.PerlinNoise(0f, Time.unscaledTime * 60f) * 2f - 1f) * (shakeIntensity * 0.35f) * damper;
            float tilt = (Mathf.PerlinNoise(Time.unscaledTime * 50f, 10f) * 2f - 1f) * shakeTiltAngle * damper;

            rectTransform.anchoredPosition = initialAnchoredPos + new Vector2(offsetX, offsetY);
            rectTransform.localRotation = initialLocalRot * Quaternion.Euler(0f, 0f, tilt);

            // Réaction amplifiée et plus nerveuse sur le crâne séparé
            if (skullRect != null)
            {
                float skullPopT = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, skullPopTime));
                float skullScaleMult = EvaluateSpring(skullPopT, 1f, hitSkullPopScale, 1f);

                float skullNoiseX = (Mathf.PerlinNoise(Time.unscaledTime * 90f, 25f) * 2f - 1f) * shakeIntensity * hitSkullShakeMultiplier * damper;
                float skullNoiseY = (Mathf.PerlinNoise(25f, Time.unscaledTime * 90f) * 2f - 1f) * (shakeIntensity * hitSkullShakeMultiplier * 0.6f) * damper;
                float skullExtraTilt = (Mathf.PerlinNoise(Time.unscaledTime * 80f, 50f) * 2f - 1f) * hitSkullTiltAngle * damper;

                skullRect.anchoredPosition = initialSkullPos + new Vector2(skullNoiseX, skullNoiseY);
                skullRect.localScale = initialSkullScale * skullScaleMult;
                skullRect.localRotation = initialSkullRot * Quaternion.Euler(0f, 0f, -tilt * 1.8f + skullExtraTilt);
            }

            yield return null;
        }

        rectTransform.anchoredPosition = initialAnchoredPos;
        rectTransform.localRotation = initialLocalRot;
        if (skullRect != null)
        {
            skullRect.anchoredPosition = initialSkullPos;
            skullRect.localScale = initialSkullScale;
            skullRect.localRotation = initialSkullRot;
        }

        shakeRoutine = null;
    }

    // --- Tests rapides dans l'Inspector (Play Mode) ---

    [ContextMenu("Test 1 : Rejouer l'apparition")]
    private void TestAppear() => PlayAppearAnimation();

    [ContextMenu("Test 2 : Prendre un coup (-15% sang)")]
    private void TestDamage() => SetBloodNormalized(realFill - 0.15f);

    [ContextMenu("Test 3 : Simuler saignement continu (Start/Stop)")]
    private void TestToggleBleed()
    {
        if (testDrainRoutine != null)
        {
            StopCoroutine(testDrainRoutine);
            testDrainRoutine = null;
            return;
        }
        testDrainRoutine = StartCoroutine(BleedSimulationCoroutine());
    }

    private IEnumerator BleedSimulationCoroutine()
    {
        while (realFill > 0f)
        {
            SetBloodNormalized(realFill - 0.025f * Time.deltaTime);
            yield return null;
        }
        testDrainRoutine = null;
    }

    [ContextMenu("Test 4 : Remettre à 100%")]
    private void TestReset()
    {
        if (testDrainRoutine != null)
        {
            StopCoroutine(testDrainRoutine);
            testDrainRoutine = null;
        }
        realFill = 1f;
        appearFillMultiplier = 1f;
    }

    private void OnDestroy()
    {
        if (runtimeMat != null) Destroy(runtimeMat);

        for (int i = 0; i < generatedSprites.Count; i++)
        {
            if (generatedSprites[i] != null)
                Destroy(generatedSprites[i]);
        }
    }
}