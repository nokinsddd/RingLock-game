using UnityEngine;

public enum ZoneType
{
    Success,
    Bad
}

public class Zone : MonoBehaviour
{
    [Header("Position")]
    [SerializeField, Range(0f, 360f)]
    private float angle = 0f;

    [Header("Gameplay")]
    public ZoneType type = ZoneType.Success;

    [Range(0f, 360f)]
    public float arcWidth = 60f;

    [Header("Curved Visual")]
    [SerializeField]
    private Transform visual;

    [SerializeField]
    private string visualName = "ZoneVisual";

    [Tooltip("Радиус кольца, по которому рисуется зона.")]
    [SerializeField]
    private float radius = 3f;

    [Tooltip("Толщина дуги зоны.")]
    [SerializeField]
    private float thickness = 0.35f;

    [Tooltip("Шаг сегмента дуги в градусах. Меньше значение = более гладкая дуга, но больше точек.")]
    [SerializeField, Range(1f, 30f)]
    private float segmentAngle = 6f;

    [SerializeField]
    private int sortingOrder = 5;

    [SerializeField]
    private Material zoneMaterial;

    [SerializeField]
    private Color successColor = new Color(0.24f, 1f, 0.48f, 0.85f);

    [SerializeField]
    private Color badColor = new Color(1f, 0.23f, 0.36f, 0.9f);

    [Header("Juice")]
    [SerializeField] private Color pulseColor = Color.white;

    [Header("Perfect Zone")]
    [SerializeField] private LineRenderer perfectLineRenderer;

    [SerializeField] private Color perfectColor = new Color(1f, 0.85f, 0.25f, 1f);

    [Tooltip("Насколько идеальная зона меньше обычной.")]
    [SerializeField] private float perfectWidthScale = 0.333f;

    [Tooltip("Минимальная ширина идеальной зоны.")]
    [SerializeField] private float perfectMinArcWidth = 0f;

    [Tooltip("Если обычная зона уже этого значения, Perfect не засчитывается.")]
    [SerializeField] private float perfectEligibleMinWidth = 0f;

    [Header("Movement")]
    [Tooltip("Скорость вращения зоны в град/сек. 0 = зона стоит.")]
    [SerializeField] private float moveSpeed = 0f;

    [Tooltip("Направление вращения: +1 или -1.")]
    [SerializeField] private int moveDirection = 1;

    [Header("Invisibility Zones")]
    [SerializeField] private bool invisActive = false;

    [Tooltip("Внутренний флаг: зона отображается как бонусная (берёт 4-й цвет из набора). " +
         "Ставится EndlessGameManager до Configure. В кампании всегда false.")]
    [SerializeField] private bool isBonus;

    [Tooltip("Полный цикл «видна → исчезла → появилась» в секундах.")]
    [SerializeField] private float invisCycle = 5.5f;

    [Tooltip("Сколько секунд зона лежит ПОЛНОСТЬЮ невидимой (плато нуля).")]
    [SerializeField] private float invisHidden = 2f;

    [Tooltip("Длительность каждого фейда (исчезновение и появление симметричны), сек.")]
    [SerializeField] private float invisFade = 0.75f;

    private float invisVisible;

    private float invisTimer;


    private bool showPerfectZone;

    private bool isPulsing;
    private float pulseTimer;
    private float currentPulseDuration;
    private float currentPulseWidthMultiplier;
    private Color currentPulseColor;

    private float cachedWidthMultiplier = 1f;
    private Color cachedStartColor = Color.white;
    private Color cachedEndColor = Color.white;
    private bool colorsCached;

    private float renderedArcWidth = -1f;
    private float lastVisualRefreshTime = -999f;
    private const float VisualRefreshInterval = 0.08f;

    private LineRenderer lineRenderer;
    private SpriteRenderer cachedSpriteRenderer;
    private bool spriteRendererResolved;
    private bool lineRendererResolved;
    private bool visualPropsInitialized;

    private Gradient solidGradient;
    private Color solidGradientColor;
    private readonly GradientColorKey[] gradientColorKeys = new GradientColorKey[2];
    private readonly GradientAlphaKey[] gradientAlphaKeys = new GradientAlphaKey[2];

    private Color appliedColor = Color.clear;
    private bool colorApplied;

    private Color originalSuccessColor;
    private Color originalBadColor;
    private Color originalPerfectColor;
    private bool cosmeticsCached;

    public float CenterAngle
    {
        get { return NormalizeAngle(angle); }
    }

    public float HalfWidth
    {
        get { return arcWidth * 0.5f; }
    }

    public bool IsActive
    {
        get { return gameObject.activeSelf; }
    }

    private void Reset()
    {
        angle = NormalizeAngle(transform.localEulerAngles.z);
    }

    private void Awake()
    {
        ApplyAngle();
        originalSuccessColor = successColor;
        originalBadColor = badColor;
        originalPerfectColor = perfectColor;
        cosmeticsCached = true;
        RefreshVisual();
    }

    private void Update()
    {
        UpdatePulse();
        UpdateMovement();
        UpdateInvisibility();
    }

    private void OnEnable()
    {
        ApplyAngle();
        RefreshVisual();
    }

    private void OnDisable()
    {
        ResetPulse();
    }

    private void OnValidate()
    {
        ApplyAngle();
        RefreshVisual();
    }

    public bool IsHitBy(float pickAngle)
    {
        if (!IsActive)
            return false;

        if (arcWidth <= 0.01f)
            return false;

        float diff = Mathf.DeltaAngle(CenterAngle, pickAngle);

        return Mathf.Abs(diff) <= HalfWidth;
    }

    public void SetAngle(float newAngle)
    {
        angle = NormalizeAngle(newAngle);
        ApplyAngle();
    }

    public void SetArcWidth(float newArcWidth)
    {
        float clampedWidth = Mathf.Clamp(newArcWidth, 0f, 360f);

        if (Mathf.Abs(clampedWidth - arcWidth) < 0.01f)
            return;

        arcWidth = clampedWidth;

        if (Mathf.Abs(arcWidth - renderedArcWidth) < 0.05f)
            return;

        if (Time.unscaledTime - lastVisualRefreshTime < VisualRefreshInterval)
            return;

        RefreshVisual();
    }

    public void Configure(ZoneType zoneType, float zoneAngle, float zoneRadius, float zoneArcWidth)
    {
        type = zoneType;
        angle = NormalizeAngle(zoneAngle);
        radius = zoneRadius;
        arcWidth = Mathf.Clamp(zoneArcWidth, 0f, 360f);
        renderedArcWidth = -1f;
        lastVisualRefreshTime = -999f;

        ApplyCosmetics();   // ← НОВОЕ
        ApplyAngle();
        RefreshVisual();
        CacheVisualState();
    }

    public void SetPerfectZoneSettings(
    bool enabled,
    float scale,
    float minArcWidth,
    float eligibleMinWidth)
    {
        showPerfectZone = enabled && type == ZoneType.Success;
        perfectWidthScale = Mathf.Clamp(scale, 0.05f, 0.95f);
        perfectMinArcWidth = Mathf.Max(0f, minArcWidth);
        perfectEligibleMinWidth = Mathf.Max(0f, eligibleMinWidth);

        ApplyVisual();
    }
    public void SetBonusVisual(bool bonus)
    {
        isBonus = bonus;
    }

    public void SetMoveSettings(bool enabled, float speed, int direction)
    {
        moveSpeed = enabled ? Mathf.Max(0f, speed) : 0f;
        moveDirection = direction >= 0 ? 1 : -1;
    }

    public void SetInvisibility(
    bool enabled,
    float cycle,
    float hidden,
    float fade)
    {
        invisActive = enabled && type == ZoneType.Success;

        invisCycle  = Mathf.Max(0.3f, cycle);
        invisHidden = Mathf.Max(0f, hidden);
        invisFade   = Mathf.Max(0.05f, fade);

        // Невидимое окно не должно съедать весь цикл.
        float nonVisible = invisHidden + 2f * invisFade;
        float maxNonVisible = invisCycle * 0.9f;

        if (nonVisible > maxNonVisible && nonVisible > 0f)
        {
            float k = maxNonVisible / nonVisible;
            invisHidden *= k;
            invisFade   *= k;
        }

        invisVisible = invisCycle - invisHidden - 2f * invisFade;

        // ВАЖНО: стартуем только в видимой части цикла.
        // Иначе зона может появиться уже исчезающей или невидимой.
        if (!invisActive)
        {
            invisTimer = 0f;
        }
        else if (invisVisible > 0.25f)
        {
            // Разнофаза, но только внутри видимого окна:
            // зона сразу видимая, но начнёт исчезать не синхронно со всеми остальными.
            invisTimer = Random.Range(0f, invisVisible * 0.9f);
        }
        else
        {
            // Если видимое окно очень короткое — просто стартуем с нуля.
            invisTimer = 0f;
        }

        ApplyVisual();
    }

    private void UpdateMovement()
    {
        if (moveSpeed <= 0f)
            return;

        angle = NormalizeAngle(angle + moveSpeed * moveDirection * Time.deltaTime);
        ApplyAngle();
    }

    private void UpdateInvisibility()
    {
        if (!invisActive)
            return;

        invisTimer += Time.deltaTime;

        if (invisTimer >= invisCycle)
            invisTimer -= invisCycle;

        ApplyInvisibilityAlpha(ComputeInvisibilityAlpha());
    }

    private float ComputeInvisibilityAlpha()
    {
        float sec = invisTimer; // 0 .. invisCycle

        // 1) видимая пауза
        if (sec < invisVisible)
            return 1f;
        sec -= invisVisible;

        // 2) плавное исчезновение 1 -> 0
        if (sec < invisFade)
            return 1f - sec / invisFade;
        sec -= invisFade;

        // 3) плато полной невидимости
        if (sec < invisHidden)
            return 0f;
        sec -= invisHidden;

        // 4) плавное появление 0 -> 1 (остаток цикла = fade при корректных данных)
        float fadeIn = invisCycle - invisVisible - invisFade - invisHidden;
        if (fadeIn <= 0f)
            return 1f;
        if (sec < fadeIn)
            return sec / fadeIn;

        return 1f;
    }

    private void ApplyInvisibilityAlpha(float alpha)
    {
        if (lineRenderer != null && lineRenderer.enabled)
        {
            if (isPulsing)
            {
                Color cs = lineRenderer.startColor; cs.a *= alpha; lineRenderer.startColor = cs;
                Color ce = lineRenderer.endColor;   ce.a *= alpha; lineRenderer.endColor = ce;
            }
            else
            {
                Color cs = cachedStartColor; cs.a *= alpha; lineRenderer.startColor = cs;
                Color ce = cachedEndColor;   ce.a *= alpha; lineRenderer.endColor = ce;
            }
        }

        if (perfectLineRenderer != null && perfectLineRenderer.enabled)
        {
            Color pc = perfectColor;
            pc.a *= alpha;
            perfectLineRenderer.startColor = pc;
            perfectLineRenderer.endColor = pc;
        }
    }

    public bool IsPerfectHit(float pickAngle)
    {
        if (type != ZoneType.Success)
            return false;

        if (!showPerfectZone)
            return false;

        if (perfectEligibleMinWidth > 0f && arcWidth < perfectEligibleMinWidth)
            return false;

        float diff = Mathf.DeltaAngle(pickAngle, CenterAngle);

        float perfectArcWidth = arcWidth * Mathf.Clamp(perfectWidthScale, 0.05f, 0.95f);

        if (perfectMinArcWidth > 0f)
        {
            perfectArcWidth = Mathf.Max(perfectArcWidth, perfectMinArcWidth);
        }

        float perfectHalfWidth = perfectArcWidth * 0.5f;

        return Mathf.Abs(diff) <= perfectHalfWidth;
    }

    private void ApplyAngle()
    {
        angle = NormalizeAngle(angle);

        transform.localEulerAngles = new Vector3(0f, 0f, angle);
    }

    private void RefreshVisual()
    {
        ResolveVisual();
        ApplyVisual();
        renderedArcWidth = arcWidth;
        lastVisualRefreshTime = Time.unscaledTime;
    }

    private void ResolveVisual()
    {
        if (visual == null)
        {
            visual = FindChildByName(transform, visualName);
        }

        if (visual == null)
        {
            Debug.LogWarning(
                $"Zone '{name}' не нашёл дочерний объект '{visualName}'. " +
                $"Создай дочерний объект ZoneVisual и добавь на него LineRenderer.",
                this
            );

            return;
        }

        if (!spriteRendererResolved)
        {
            cachedSpriteRenderer = visual.GetComponent<SpriteRenderer>();
            spriteRendererResolved = true;
        }

        if (cachedSpriteRenderer != null)
        {
            cachedSpriteRenderer.enabled = false;
        }

        if (!lineRendererResolved)
        {
            if (lineRenderer == null)
            {
                lineRenderer = visual.GetComponent<LineRenderer>();
            }

            lineRendererResolved = true;
        }

        if (lineRenderer == null)
        {
            Debug.LogWarning(
                $"У объекта '{visual.name}' нет компонента LineRenderer. " +
                $"Добавь LineRenderer на ZoneVisual, чтобы зона рисовалась дугой.",
                visual
            );
        }
    }

    private void ApplyVisual()
    {
        if (visual == null || lineRenderer == null)
            return;

        transform.localPosition = Vector3.zero;
        transform.localScale = Vector3.one;

        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;
        visual.localScale = Vector3.one;

        if (!visualPropsInitialized)
        {
            lineRenderer.useWorldSpace = false;
            lineRenderer.loop = false;
            lineRenderer.alignment = LineAlignment.View;
            lineRenderer.numCapVertices = 0;
            lineRenderer.numCornerVertices = 0;
            lineRenderer.startWidth = thickness;
            lineRenderer.endWidth = thickness;
            lineRenderer.widthMultiplier = 1f;
            lineRenderer.sortingOrder = sortingOrder;
            visualPropsInitialized = true;
        }

        if (zoneMaterial != null && lineRenderer.sharedMaterial != zoneMaterial)
        {
            lineRenderer.sharedMaterial = zoneMaterial;
            colorApplied = false;
        }

        bool geomVisible = arcWidth > 0.01f;

        lineRenderer.enabled = geomVisible;

        if (!geomVisible)
        {
            lineRenderer.positionCount = 0;
            return;
        }

        Color color = type == ZoneType.Success ? successColor : badColor;

        if (!colorApplied || appliedColor != color)
        {
            SetSolidGradient(color);
            appliedColor = color;
            colorApplied = true;
        }

        int segments = GetSegmentCount();

        if (segments <= 0)
        {
            lineRenderer.positionCount = 0;
            return;
        }

        lineRenderer.positionCount = segments + 1;

        float halfWidth = HalfWidth;

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float deltaDegrees = Mathf.Lerp(-halfWidth, halfWidth, t);

            Vector3 point = GetArcPoint(deltaDegrees);

            lineRenderer.SetPosition(i, point);
        }

        ApplyPerfectVisual();
    }

    private void ApplyCosmetics()
    {
        if (!cosmeticsCached)
            return;

        Color[] c = ShopService.GetCurrentZoneColors();

        if (c == null || c.Length < 3)
        {
            successColor = originalSuccessColor;
            badColor = originalBadColor;
            perfectColor = originalPerfectColor;
            return;
        }

        badColor = c[1];
        perfectColor = c[2];

        if (isBonus)
        {
            successColor = c.Length >= 4 ? c[3] : originalSuccessColor;
        }
        else
        {
            successColor = c[0];
        }
    }

    private void ApplyPerfectVisual()
    {
        if (perfectLineRenderer == null)
            return;

        bool canHavePerfect = showPerfectZone && type == ZoneType.Success && arcWidth > 0.01f;

        perfectLineRenderer.enabled = canHavePerfect;

        if (!canHavePerfect)
        {
            perfectLineRenderer.positionCount = 0;
            return;
        }

        Transform perfectTransform = perfectLineRenderer.transform;

        perfectTransform.localPosition = Vector3.zero;
        perfectTransform.localRotation = Quaternion.identity;
        perfectTransform.localScale = Vector3.one;

        perfectLineRenderer.useWorldSpace = false;
        perfectLineRenderer.loop = false;
        perfectLineRenderer.alignment = LineAlignment.View;

        perfectLineRenderer.numCapVertices = 0;
        perfectLineRenderer.numCornerVertices = 0;

        if (zoneMaterial != null && perfectLineRenderer.sharedMaterial != zoneMaterial)
        {
            perfectLineRenderer.sharedMaterial = zoneMaterial;
        }

        float perfectArcWidth = arcWidth * Mathf.Clamp(perfectWidthScale, 0.05f, 0.95f);

        if (perfectMinArcWidth > 0f)
        {
            perfectArcWidth = Mathf.Max(perfectArcWidth, perfectMinArcWidth);
        }

        perfectArcWidth = Mathf.Clamp(perfectArcWidth, 0f, 360f);

        if (perfectArcWidth <= 0.01f)
        {
            perfectLineRenderer.positionCount = 0;
            return;
        }

        int segments = Mathf.Max(
            2,
            Mathf.CeilToInt(perfectArcWidth / Mathf.Max(1f, segmentAngle))
        );

        perfectLineRenderer.positionCount = segments + 1;

        float halfWidth = perfectArcWidth * 0.5f;

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float deltaDegrees = Mathf.Lerp(-halfWidth, halfWidth, t);

            Vector3 point = GetArcPoint(deltaDegrees);

            perfectLineRenderer.SetPosition(i, point);
        }

        float perfectThickness = thickness * 0.75f;

        perfectLineRenderer.startWidth = perfectThickness;
        perfectLineRenderer.endWidth = perfectThickness;
        perfectLineRenderer.widthMultiplier = 1f;

        perfectLineRenderer.startColor = perfectColor;
        perfectLineRenderer.endColor = perfectColor;

        perfectLineRenderer.sortingOrder = sortingOrder + 1;
    }

    private void SetSolidGradient(Color color)
    {
        if (solidGradient == null)
        {
            solidGradient = new Gradient();
        }

        if (solidGradientColor != color)
        {
            gradientColorKeys[0] = new GradientColorKey(color, 0f);
            gradientColorKeys[1] = new GradientColorKey(color, 1f);
            gradientAlphaKeys[0] = new GradientAlphaKey(color.a, 0f);
            gradientAlphaKeys[1] = new GradientAlphaKey(color.a, 1f);

            solidGradient.SetKeys(gradientColorKeys, gradientAlphaKeys);
            solidGradientColor = color;
        }

        lineRenderer.colorGradient = solidGradient;
    }

    private void CacheVisualState()
    {
        if (lineRenderer == null)
            return;

        cachedWidthMultiplier = lineRenderer.widthMultiplier;
        cachedStartColor = lineRenderer.startColor;
        cachedEndColor = lineRenderer.endColor;
        colorsCached = true;
    }

    public void PulseFlash(Color color, float duration = 0.12f, float widthMultiplier = 2.2f)
    {
        if (lineRenderer == null)
            return;

        if (!colorsCached)
            CacheVisualState();

        currentPulseColor = color;
        currentPulseDuration = Mathf.Max(0.01f, duration);
        currentPulseWidthMultiplier = Mathf.Max(1f, widthMultiplier);

        pulseTimer = 0f;
        isPulsing = true;
    }

    private void UpdatePulse()
    {
        if (!isPulsing || lineRenderer == null)
            return;

        pulseTimer += Time.deltaTime;

        float t = Mathf.Clamp01(pulseTimer / currentPulseDuration);
        float wave = Mathf.Sin(t * Mathf.PI);

        lineRenderer.widthMultiplier = Mathf.Lerp(
            cachedWidthMultiplier,
            cachedWidthMultiplier * currentPulseWidthMultiplier,
            wave
        );

        Color start = Color.Lerp(cachedStartColor, currentPulseColor, wave * 0.85f);
        Color end = Color.Lerp(cachedEndColor, currentPulseColor, wave * 0.85f);

        lineRenderer.startColor = start;
        lineRenderer.endColor = end;

        if (t >= 1f)
            ResetPulse();
    }

    private void ResetPulse()
    {
        isPulsing = false;

        if (lineRenderer == null)
            return;

        lineRenderer.widthMultiplier = cachedWidthMultiplier;
        lineRenderer.startColor = cachedStartColor;
        lineRenderer.endColor = cachedEndColor;
    }

    private int GetSegmentCount()
    {
        if (arcWidth <= 0.01f)
            return 0;

        float safeSegmentAngle = Mathf.Max(1f, segmentAngle);

        int segments = Mathf.CeilToInt(arcWidth / safeSegmentAngle);

        return Mathf.Max(2, segments);
    }

    private Vector3 GetArcPoint(float deltaDegrees)
    {
        float rad = deltaDegrees * Mathf.Deg2Rad;

        float x = radius * Mathf.Sin(rad);
        float y = radius * Mathf.Cos(rad);

        return new Vector3(x, y, 0f);
    }

    private float NormalizeAngle(float value)
    {
        value %= 360f;

        if (value < 0f)
            value += 360f;

        return value;
    }

    private static Transform FindChildByName(Transform parent, string childName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);

            if (child.name == childName)
                return child;

            Transform found = FindChildByName(child, childName);

            if (found != null)
                return found;
        }

        return null;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (arcWidth <= 0.01f)
            return;

        Gizmos.color = type == ZoneType.Success ? Color.green : Color.red;

        int segments = GetSegmentCount();

        if (segments <= 0)
            return;

        float halfWidth = HalfWidth;

        Vector3 previous = GetArcPoint(-halfWidth);

        for (int i = 1; i <= segments; i++)
        {
            float t = i / (float)segments;
            float deltaDegrees = Mathf.Lerp(-halfWidth, halfWidth, t);

            Vector3 current = GetArcPoint(deltaDegrees);

            Gizmos.DrawLine(previous, current);

            previous = current;
        }
    }
#endif
}