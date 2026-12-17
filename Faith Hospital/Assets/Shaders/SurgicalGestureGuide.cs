using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class SurgicalGestureGuide : MonoBehaviour
{
    [Header("Modules actifs (Cocher / Décocher selon le geste)")] [SerializeField]
    private bool enableGhostTool = true;

    [SerializeField] private bool enableDashedLine = true;
    [SerializeField] private bool enableApproachRing = true;
    [SerializeField] private bool enableEndTarget = true;

    [Header("1. Trajet dans le Canvas (2 points A -> B, ou plusieurs pour une courbe)")] [SerializeField]
    private Vector3[] waypoints;

    [SerializeField] private bool playOnEnable = true;
    [SerializeField] private float cycleDuration = 1.6f;
    [SerializeField] private float pauseBetweenLoops = 0.35f;

    [Header("2. RawImage Fantôme (Outil / Main / Flèche de A vers B)")] [SerializeField]
    private RawImage ghostRawImage;

    [SerializeField] private Color ghostColor = new Color(1.00f, 0.95f, 0.84f, 0.85f); // Parchemin #FFF2D6
    [Range(0f, 1f)] [SerializeField] private float ghostOpacity = 1f;
    [SerializeField] private bool alignToPath = false;
    [SerializeField] private float rotationOffset = 0f;
    [SerializeField] private float grabPinchScale = 0.82f; // Effet "je clique/attrape" en A
    [SerializeField] private float travelLiftScale = 1.08f; // Légère élévation pendant le glissement

    [Header("3. Chemin en pointillés (RawImage ou Texture directe)")] [SerializeField]
    private RawImage pathLineTemplate;

    [Tooltip("Optionnel : glisser directement la texture de pointillés si Path Line Template est vide")]
    [SerializeField]
    private Texture dashedLineTexture;

    [SerializeField] private Color dashedLineColor = Color.white;
    [Range(0f, 1f)] [SerializeField] private float dashedLineOpacity = 1f;
    [SerializeField] private float lineThickness = 18f;

    [Tooltip("Largeur en unités UI d'une répétition de motif pointillé")] [SerializeField]
    private float dashTileLength = 40f;

    [SerializeField] private bool scrollDashedTexture = true;
    [SerializeField] private float dashScrollSpeed = -1.8f;

    [Tooltip("Dessine le trait progressivement en même temps que le curseur avance")] [SerializeField]
    private bool progressiveLineDraw = true;

    [Range(2, 24)] [SerializeField] private int curveSubdivisions = 12;

    [Header("4. Cercles Osu! (RawImage Départ A & Cible B)")] [SerializeField]
    private RawImage startApproachRing; // Anneau qui rétrécit sur A

    [SerializeField] private Color approachRingColor = new Color(1.00f, 0.95f, 0.84f, 1.00f);
    [Range(0f, 1f)] [SerializeField] private float approachRingOpacity = 1f;
    [SerializeField] private float approachStartScale = 2.2f;
    [SerializeField] private float approachEndScale = 0.85f;
    [SerializeField] private RawImage endTargetMarker; // Cible qui pulse en B
    [SerializeField] private Color endTargetColor = new Color(1.00f, 0.95f, 0.84f, 1.00f);
    [Range(0f, 1f)] [SerializeField] private float endTargetOpacity = 1f;
    [SerializeField] private float targetPulseScale = 1.25f;

    [Header("5. Apparition, Fondu & Opacité globale")] [Range(0f, 1f)] [SerializeField]
    private float masterOpacity = 1f;

    [Tooltip("Délai en secondes avant d'afficher l'aide (0 = immédiat, ex: 3 = aide après hésitation)")]
    [SerializeField]
    private float delayBeforeShow = 0f;

    [SerializeField] private float fadeDuration = 0.22f;

    private RectTransform guideRootRect;
    private CanvasGroup canvasGroup;
    private Material runtimeLineMat;
    private readonly List<RawImage> lineSegments = new List<RawImage>();
    private readonly List<Vector3> localPoints = new List<Vector3>();

    private Vector3 initialGhostScale;
    private Vector3 initialRingScale;
    private Vector3 initialTargetScale;
    private bool scalesCaptured;

    private float uvOffset;
    private float loopTimer;
    private float delayTimer;
    private float currentAlpha;
    private float targetAlpha;
    public bool isPlaying;

    private RectTransform canvasRect;

    private static readonly int ColorPropID = Shader.PropertyToID("_Color");
    private static readonly int BaseColorPropID = Shader.PropertyToID("_BaseColor");

    private void Awake()
    {
        guideRootRect = GetComponent<RectTransform>();
        canvasRect = GetComponentInParent<Canvas>().rootCanvas.transform as RectTransform;

        EnsureCanvasGroup();
        CaptureInitialScales();
        DisableRaycasts();
        InitPathSegments();
        ApplyInitialColors();
        HideBeginning();
    }

    private void EnsureCanvasGroup()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
    }

    private void CaptureInitialScales()
    {
        if (scalesCaptured) return;
        if (ghostRawImage != null) initialGhostScale = ghostRawImage.rectTransform.localScale;
        if (startApproachRing != null) initialRingScale = startApproachRing.rectTransform.localScale;
        if (endTargetMarker != null) initialTargetScale = endTargetMarker.rectTransform.localScale;
        scalesCaptured = true;
    }

    private void DisableRaycasts()
    {
        if (ghostRawImage != null) ghostRawImage.raycastTarget = false;
        if (startApproachRing != null) startApproachRing.raycastTarget = false;
        if (endTargetMarker != null) endTargetMarker.raycastTarget = false;
        if (pathLineTemplate != null) pathLineTemplate.raycastTarget = false;
    }

    private void ApplyInitialColors()
    {
        float editMaster = Application.isPlaying ? 1f : masterOpacity;

        if (ghostRawImage != null)
        {
            Color c = ghostColor;
            c.a *= ghostOpacity * editMaster;
            ghostRawImage.color = c;
        }

        if (startApproachRing != null)
        {
            Color c = approachRingColor;
            c.a *= approachRingOpacity * editMaster;
            startApproachRing.color = c;
        }

        if (endTargetMarker != null)
        {
            Color c = endTargetColor;
            c.a *= endTargetOpacity * editMaster;
            endTargetMarker.color = c;
        }

        if (pathLineTemplate != null)
        {
            Color c = dashedLineColor;
            c.a *= dashedLineOpacity * editMaster;
            pathLineTemplate.color = c;
        }
    }

    private void InitPathSegments()
    {
        lineSegments.Clear();
        if (pathLineTemplate != null)
        {
            ConfigureLineSegmentRect(pathLineTemplate.rectTransform);
            if (dashedLineTexture != null) pathLineTemplate.texture = dashedLineTexture;

            Color c = dashedLineColor;
            c.a *= dashedLineOpacity;
            pathLineTemplate.color = c;

            if (pathLineTemplate.material != null && pathLineTemplate.material != pathLineTemplate.defaultMaterial)
            {
                runtimeLineMat = new Material(pathLineTemplate.material);
                pathLineTemplate.material = runtimeLineMat;
            }

            lineSegments.Add(pathLineTemplate);
        }
    }

    private static void ConfigureLineSegmentRect(RectTransform rt)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.localScale = Vector3.one;
    }

    private void OnEnable()
    {
        Debug.Log($"[Guide] OnEnable playOnEnable={playOnEnable}");
        EnsureCanvasGroup();
        CaptureInitialScales();
        if (playOnEnable)
            ShowGuide();
    }

    private void OnDisable()
    {
        Debug.Log("[Guide] OnDisable");
        isPlaying = false;
        currentAlpha = 0f;
        targetAlpha = 0f;
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    private void Update()
    {
        if (!isPlaying || waypoints == null || waypoints.Length < 2)
        {
            return;
        }

        try
        {
            // 1. Gestion du délai avant apparition (si delayBeforeShow > 0)
            if (targetAlpha > 0f && delayTimer > 0f)
            {
                delayTimer -= Time.unscaledDeltaTime;
                if (delayTimer > 0f)
                {
                    if (canvasGroup != null) canvasGroup.alpha = 0f;
                    return;
                }

                loopTimer = 0f;
                SetElementsVisible(true);
            }

            // 2. Fondu doux entrant / sortant + opacité globale via CanvasGroup
            if (canvasGroup != null)
            {
                if (fadeDuration <= 0.001f)
                {
                    currentAlpha = targetAlpha;
                }
                else
                {
                    float step = Time.unscaledDeltaTime / fadeDuration;
                    currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, step);
                }

                canvasGroup.alpha = currentAlpha * masterOpacity;

                if (targetAlpha <= 0f && currentAlpha <= 0.001f)
                {
                    isPlaying = false;
                    SetElementsVisible(false);
                    return;
                }
            }

            RebuildLocalPathPoints();
            if (localPoints.Count < 2) return;

            if (scrollDashedTexture)
            {
                uvOffset += dashScrollSpeed * Time.unscaledDeltaTime;
                if (uvOffset > 100f || uvOffset < -100f) uvOffset %= 1f;
            }

            float totalCycle = Mathf.Max(0.2f, cycleDuration) + Mathf.Max(0f, pauseBetweenLoops);
            loopTimer += Time.unscaledDeltaTime;
            if (loopTimer >= totalCycle)
                loopTimer -= totalCycle;

            float actionT = Mathf.Clamp01(loopTimer / Mathf.Max(0.2f, cycleDuration));
            bool inPause = loopTimer > cycleDuration;

            UpdateApproachRing(actionT, inPause);
            UpdateGhostRawImage(actionT, inPause);
            UpdateDashedPath(actionT, inPause);
            UpdateEndTarget(actionT, inPause);
        }
        catch (System.Exception e) { Debug.LogException(e, this); isPlaying = false; }
    }

    private void RebuildLocalPathPoints()
    {
        localPoints.Clear();

        List<Vector3> validPts = new List<Vector3>();
        for (int i = 0; i < waypoints.Length; i++)
        {
            Vector3 world = canvasRect.TransformPoint(waypoints[i]);
            Vector3 lp = guideRootRect.InverseTransformPoint(world);
            lp.z = 0f;
            validPts.Add(lp);
        }

        if (validPts.Count < 2) return;

        if (validPts.Count == 2 || curveSubdivisions <= 2)
        {
            localPoints.AddRange(validPts);
            return;
        }

        for (int i = 0; i < validPts.Count - 1; i++)
        {
            Vector3 p0 = validPts[Mathf.Max(0, i - 1)];
            Vector3 p1 = validPts[i];
            Vector3 p2 = validPts[i + 1];
            Vector3 p3 = validPts[Mathf.Min(validPts.Count - 1, i + 2)];

            int steps = (i == validPts.Count - 2) ? curveSubdivisions : curveSubdivisions - 1;
            for (int s = 0; s < steps; s++)
            {
                float t = (float)s / (curveSubdivisions - 1);
                localPoints.Add(EvaluateCatmullRom(p0, p1, p2, p3, t));
            }
        }
    }

    private static Vector3 EvaluateCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }

    private void UpdateApproachRing(float actionT, bool inPause)
    {
        if (startApproachRing == null) return;
        if (!enableApproachRing)
        {
            startApproachRing.enabled = false;
            return;
        }

        startApproachRing.enabled = true;
        RectTransform ringRect = startApproachRing.rectTransform;
        ringRect.localPosition = localPoints[0];

        float ringT = Mathf.Clamp01(actionT / 0.30f);
        float scaleMult = Mathf.Lerp(approachStartScale, approachEndScale, 1f - Mathf.Pow(1f - ringT, 2f));
        ringRect.localScale = initialRingScale * scaleMult;

        float fadeAlpha =
            inPause ? 0f : (ringT < 0.85f ? Mathf.Clamp01(ringT * 3f) : Mathf.InverseLerp(1f, 0.85f, ringT));
        float externalAlpha =
            startApproachRing.transform.IsChildOf(guideRootRect) ? 1f : (currentAlpha * masterOpacity);
        Color c = approachRingColor;
        c.a = approachRingColor.a * approachRingOpacity * fadeAlpha * externalAlpha;
        startApproachRing.color = c;
    }

    private void UpdateGhostRawImage(float actionT, bool inPause)
    {
        if (ghostRawImage == null) return;
        if (!enableGhostTool)
        {
            ghostRawImage.enabled = false;
            return;
        }

        ghostRawImage.enabled = true;
        if (inPause)
        {
            Color hidden = ghostColor;
            hidden.a = 0f;
            ghostRawImage.color = hidden;
            return;
        }

        float moveT = Mathf.Clamp01((actionT - 0.22f) / 0.63f);
        float easedMove = Mathf.SmoothStep(0f, 1f, moveT);

        Vector3 pos = EvaluatePointAlongPolyline(easedMove, out Vector3 tangent);
        RectTransform ghostRect = ghostRawImage.rectTransform;
        ghostRect.localPosition = pos;

        if (alignToPath && tangent.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg + rotationOffset;
            ghostRect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        float scaleMult;
        if (actionT < 0.22f)
        {
            float grabT = actionT / 0.22f;
            scaleMult = Mathf.Lerp(1.15f, grabPinchScale, Mathf.Sin(grabT * Mathf.PI * 0.5f));
        }
        else if (actionT < 0.85f)
        {
            float arc = Mathf.Sin(moveT * Mathf.PI);
            scaleMult = Mathf.Lerp(grabPinchScale, travelLiftScale, arc);
        }
        else
        {
            float releaseT = (actionT - 0.85f) / 0.15f;
            scaleMult = Mathf.Lerp(grabPinchScale, 1.05f, releaseT);
        }

        ghostRect.localScale = initialGhostScale * scaleMult;

        float fadeIn = Mathf.Clamp01(actionT / 0.12f);
        float fadeOut = actionT > 0.85f ? Mathf.InverseLerp(1f, 0.85f, actionT) : 1f;
        float externalAlpha = ghostRawImage.transform.IsChildOf(guideRootRect) ? 1f : (currentAlpha * masterOpacity);
        Color c = ghostColor;
        c.a = ghostColor.a * ghostOpacity * fadeIn * fadeOut * externalAlpha;
        ghostRawImage.color = c;
    }

    private void UpdateDashedPath(float actionT, bool inPause)
    {
        if (!enableDashedLine || (pathLineTemplate == null && dashedLineTexture == null))
        {
            for (int i = 0; i < lineSegments.Count; i++)
            {
                if (lineSegments[i] != null) lineSegments[i].enabled = false;
            }

            return;
        }

        float cycleFadeIn = progressiveLineDraw ? 1f : Mathf.Clamp01(actionT / 0.12f);
        float cycleFadeOut = actionT > 0.85f ? Mathf.InverseLerp(1f, 0.85f, actionT) : 1f;
        float cycleAlpha = inPause ? 0f : (cycleFadeIn * cycleFadeOut);

        if (cycleAlpha <= 0.001f)
        {
            for (int i = 0; i < lineSegments.Count; i++)
            {
                if (lineSegments[i] != null) lineSegments[i].enabled = false;
            }

            return;
        }

        float maxProgress = progressiveLineDraw
            ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((actionT - 0.15f) / 0.72f))
            : 1f;

        float totalLength = 0f;
        for (int i = 0; i < localPoints.Count - 1; i++)
            totalLength += Vector3.Distance(localPoints[i], localPoints[i + 1]);

        float visibleLengthLimit = totalLength * maxProgress;
        float accumulatedDist = 0f;
        float tileLen = Mathf.Max(2f, dashTileLength);

        int neededSegments = localPoints.Count - 1;
        EnsureSegmentPoolSize(neededSegments);

        if (runtimeLineMat != null)
        {
            Color matCol = dashedLineColor;
            matCol.a = dashedLineColor.a * dashedLineOpacity * cycleAlpha * currentAlpha * masterOpacity;
            if (runtimeLineMat.HasProperty(BaseColorPropID)) runtimeLineMat.SetColor(BaseColorPropID, matCol);
            if (runtimeLineMat.HasProperty(ColorPropID)) runtimeLineMat.SetColor(ColorPropID, matCol);
        }

        for (int i = 0; i < lineSegments.Count; i++)
        {
            RawImage seg = lineSegments[i];
            if (i >= neededSegments || visibleLengthLimit <= 0.01f)
            {
                seg.enabled = false;
                continue;
            }

            Vector3 pA = localPoints[i];
            Vector3 pB = localPoints[i + 1];
            float fullSegLen = Vector3.Distance(pA, pB);

            if (accumulatedDist >= visibleLengthLimit || fullSegLen <= 0.01f)
            {
                seg.enabled = false;
                accumulatedDist += fullSegLen;
                continue;
            }

            float drawLen = Mathf.Min(fullSegLen, visibleLengthLimit - accumulatedDist);
            Vector3 dir = (pB - pA) / fullSegLen;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            seg.enabled = true;
            float externalAlpha = seg.transform.IsChildOf(guideRootRect) ? 1f : (currentAlpha * masterOpacity);
            Color segColor = dashedLineColor;
            segColor.a = dashedLineColor.a * dashedLineOpacity * cycleAlpha * externalAlpha;
            seg.color = segColor;

            if (dashedLineTexture != null && seg.texture != dashedLineTexture)
                seg.texture = dashedLineTexture;

            RectTransform segRt = seg.rectTransform;
            segRt.localPosition = pA;
            segRt.localRotation = Quaternion.Euler(0f, 0f, angle);
            segRt.sizeDelta = new Vector2(drawLen, lineThickness);

            Rect uv = seg.uvRect;
            uv.x = (accumulatedDist / tileLen) + uvOffset;
            uv.width = drawLen / tileLen;
            seg.uvRect = uv;

            accumulatedDist += fullSegLen;
        }
    }

    private void EnsureSegmentPoolSize(int count)
    {
        while (lineSegments.Count < count)
        {
            RawImage clone;
            if (pathLineTemplate != null)
            {
                clone = Instantiate(pathLineTemplate, pathLineTemplate.transform.parent);
                clone.name = $"{pathLineTemplate.name}_Seg_{lineSegments.Count}";
                if (runtimeLineMat != null) clone.material = runtimeLineMat;
            }
            else
            {
                GameObject segObj = new GameObject($"PathLine_Seg_{lineSegments.Count}", typeof(RectTransform),
                    typeof(RawImage));
                segObj.transform.SetParent(guideRootRect, false);
                segObj.transform.SetSiblingIndex(0);
                clone = segObj.GetComponent<RawImage>();
                clone.texture = dashedLineTexture;
                clone.color = dashedLineColor;
            }

            clone.raycastTarget = false;
            ConfigureLineSegmentRect(clone.rectTransform);
            lineSegments.Add(clone);
        }
    }

    private void UpdateEndTarget(float actionT, bool inPause)
    {
        if (endTargetMarker == null) return;
        if (!enableEndTarget)
        {
            endTargetMarker.enabled = false;
            return;
        }

        endTargetMarker.enabled = true;
        float fadeIn = Mathf.Clamp01(actionT / 0.12f);
        float fadeOut = actionT > 0.85f ? Mathf.InverseLerp(1f, 0.85f, actionT) : 1f;
        float externalAlpha = endTargetMarker.transform.IsChildOf(guideRootRect) ? 1f : (currentAlpha * masterOpacity);

        Color c = endTargetColor;
        c.a = inPause ? 0f : (endTargetColor.a * endTargetOpacity * fadeIn * fadeOut * externalAlpha);
        endTargetMarker.color = c;

        RectTransform targetRect = endTargetMarker.rectTransform;
        targetRect.localPosition = localPoints[localPoints.Count - 1];

        float arriveT = inPause ? 0f : Mathf.Clamp01((actionT - 0.70f) / 0.30f);
        float pulse = Mathf.Sin(arriveT * Mathf.PI);
        targetRect.localScale = initialTargetScale * Mathf.Lerp(1f, targetPulseScale, pulse);
    }

    private Vector3 EvaluatePointAlongPolyline(float t01, out Vector3 tangent)
    {
        t01 = Mathf.Clamp01(t01);
        int lastIdx = localPoints.Count - 1;
        tangent = (localPoints[lastIdx] - localPoints[0]).normalized;

        if (lastIdx == 0) return localPoints[0];
        if (t01 <= 0f)
        {
            tangent = (localPoints[1] - localPoints[0]).normalized;
            return localPoints[0];
        }

        if (t01 >= 1f)
        {
            tangent = (localPoints[lastIdx] - localPoints[lastIdx - 1]).normalized;
            return localPoints[lastIdx];
        }

        float totalLength = 0f;
        for (int i = 0; i < lastIdx; i++)
            totalLength += Vector3.Distance(localPoints[i], localPoints[i + 1]);

        if (totalLength <= 0.0001f) return localPoints[0];

        float targetDist = t01 * totalLength;
        float accumulated = 0f;

        for (int i = 0; i < lastIdx; i++)
        {
            float segLen = Vector3.Distance(localPoints[i], localPoints[i + 1]);
            if (accumulated + segLen >= targetDist)
            {
                float localT = segLen > 0.0001f ? (targetDist - accumulated) / segLen : 0f;
                tangent = (localPoints[i + 1] - localPoints[i]).normalized;
                return Vector3.Lerp(localPoints[i], localPoints[i + 1], localT);
            }

            accumulated += segLen;
        }

        return localPoints[lastIdx];
    }

    // --- Méthodes publiques pour le gameplay ---

    public void ShowGuide()
    {
        Debug.Log($"[Guide] ShowGuide active={gameObject.activeInHierarchy} waypoints={(waypoints == null ? -1 : waypoints.Length)}"); 
        
        EnsureCanvasGroup();
        isPlaying = true;
        loopTimer = 0f;
        delayTimer = Mathf.Max(0f, delayBeforeShow);
        targetAlpha = 1f;

        if (delayTimer > 0f)
        {
            currentAlpha = 0f;
            canvasGroup.alpha = 0f;
            SetElementsVisible(false);
        }
        else
        {
            SetElementsVisible(true);
            if (fadeDuration <= 0.001f)
            {
                currentAlpha = 1f;
                canvasGroup.alpha = masterOpacity;
            }
        }
    }

    private void HideBeginning()
    {
        targetAlpha = 0f;
        delayTimer = 0f;
        isPlaying = false;
        currentAlpha = 0f;
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        SetElementsVisible(false);
    }

    public void HideGuide()
    {
        
        Debug.Log("[Guide] HideGuide");
        targetAlpha = 0f;
        delayTimer = 0f;

        if (!gameObject.activeInHierarchy || fadeDuration <= 0.001f)
        {
            isPlaying = false;
            currentAlpha = 0f;
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            SetElementsVisible(false);
        }
    }

    public void SetMasterOpacity(float opacity01)
    {
        masterOpacity = Mathf.Clamp01(opacity01);
        if (!Application.isPlaying)
            ApplyInitialColors();
    }

    public void SetElementsOpacity(float ghost, float dashedLine, float approachRing, float endTarget)
    {
        ghostOpacity = Mathf.Clamp01(ghost);
        dashedLineOpacity = Mathf.Clamp01(dashedLine);
        approachRingOpacity = Mathf.Clamp01(approachRing);
        endTargetOpacity = Mathf.Clamp01(endTarget);
        if (!Application.isPlaying)
            ApplyInitialColors();
    }

    public void SetModulesActive(bool ghostTool, bool dashedLine, bool approachRing, bool endTarget)
    {
        enableGhostTool = ghostTool;
        enableDashedLine = dashedLine;
        enableApproachRing = approachRing;
        enableEndTarget = endTarget;
    }

    public void SetWaypoints(Vector3 pointA, Vector3 pointB)
    {
        waypoints = new[] { pointA, pointB };
        ShowGuide();
    }

    public void SetWaypoints(Vector3[] newWaypoints)
    {
        waypoints = newWaypoints;
        ShowGuide();
    }

    private void SetElementsVisible(bool visible)
    {
        if (ghostRawImage != null) ghostRawImage.enabled = visible && enableGhostTool;
        if (startApproachRing != null) startApproachRing.enabled = visible && enableApproachRing;
        if (endTargetMarker != null) endTargetMarker.enabled = visible && enableEndTarget;

        for (int i = 0; i < lineSegments.Count; i++)
        {
            if (lineSegments[i] != null)
                lineSegments[i].enabled = visible && enableDashedLine;
        }
    }

    // --- Boutons de test rapide dans l'Inspector (Play Mode) ---

    [ContextMenu("Test 1 : Afficher le guide (ShowGuide)")]
    private void TestShowGuide() => ShowGuide();

    [ContextMenu("Test 2 : Masquer le guide (HideGuide)")]
    private void TestHideGuide() => HideGuide();

    private void OnDestroy()
    {
        if (runtimeLineMat != null) Destroy(runtimeLineMat);
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            ApplyInitialColors();
    }

    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Length < 2) return;

        Gizmos.color = new Color(1f, 0.92f, 0.75f, 0.9f);
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            Gizmos.DrawWireSphere(waypoints[i], 0.03f);
            if (i < waypoints.Length - 1 && waypoints[i + 1] != null)
                Gizmos.DrawLine(waypoints[i], waypoints[i + 1]);
        }
    }
}