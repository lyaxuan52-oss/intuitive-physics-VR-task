using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// High-quality VR ray stabilization system - Low latency optimized version
/// </summary>
public class ProfessionalVRPointerStabilizer : MonoBehaviour
{
    [Header("=== Core Components ===")]
    public XRRayInteractor rayInteractor;
    public XRInteractorLineVisual lineVisual;

    [Header("=== Ray Display ===")]
    [Range(0.1f, 2f)]
    public float rayDisplayLength = 0.35f;

    [Range(0.001f, 0.01f)]
    public float rayWidth = 0.003f;

    [Header("=== Pointer Dot ===")]
    [Range(0.005f, 0.1f)]
    public float dotSize = 0.03f;

    public Color dotColor = new Color(1f, 0f, 0f, 1f);

    [Header("=== Stability Parameters ===")]
    [Tooltip("Lower = more stable but slower response")]
    [Range(0.05f, 0.3f)]
    public float positionSmoothing = 0.12f;

    [Tooltip("Movement threshold in meters")]
    [Range(0.0001f, 0.01f)]
    public float movementThreshold = 0.002f;

    [Tooltip("History frames for averaging")]
    [Range(3, 15)]
    public int averageFrames = 6;

    [Tooltip("Adaptive stabilization - stronger when static")]
    public bool adaptiveStabilization = true;

    [Tooltip("Predictive smoothing - reduces lag")]
    public bool usePredictiveSmoothing = true;

    [Header("=== Detection Settings ===")]
    public DetectionMode detectionMode = DetectionMode.OnlyTarget;

    public string targetObjectName = "target";

    public float maxRayDistance = 50f;

    public enum DetectionMode
    {
        OnlyTarget,
        AllObjects,
        DefaultLayer
    }

    // Internal variables
    private GameObject stabilizedDot;
    private LineRenderer customLineRenderer;
    private MeshRenderer dotRenderer;

    private Vector3 targetHitPoint;
    private Vector3 smoothedHitPoint;
    private Vector3[] positionBuffer;
    private int bufferIndex = 0;
    private bool isInitialized = false;

    // Adaptive stabilization
    private float velocityMagnitude = 0f;
    private Vector3 lastFramePosition;
    private Vector3 lastRawPosition;
    private float dynamicSmoothing;

    // State
    private bool isPointingAtTarget = false;
    private Vector3 lastValidNormal;

    private LayerMask raycastMask;

    private void Awake()
    {
        if (rayInteractor == null)
            rayInteractor = GetComponent<XRRayInteractor>();

        if (lineVisual == null)
            lineVisual = GetComponent<XRInteractorLineVisual>();

        SetupLayerMask();

        positionBuffer = new Vector3[averageFrames];
        dynamicSmoothing = positionSmoothing;
    }

    private void Start()
    {
        ConfigureSystemRay();
        CreateStabilizedDot();
        CreateCustomLineRenderer();
    }

    private void SetupLayerMask()
    {
        switch (detectionMode)
        {
            case DetectionMode.OnlyTarget:
                raycastMask = ~0;
                break;

            case DetectionMode.AllObjects:
                raycastMask = ~0;
                break;

            case DetectionMode.DefaultLayer:
                raycastMask = LayerMask.GetMask("Default");
                break;
        }
    }

    private void ConfigureSystemRay()
    {
        if (lineVisual != null)
        {
            lineVisual.enabled = false;
        }

        if (rayInteractor != null)
        {
            rayInteractor.maxRaycastDistance = maxRayDistance;
            rayInteractor.lineType = XRRayInteractor.LineType.StraightLine;
        }
    }

    private void CreateCustomLineRenderer()
    {
        GameObject lineObj = new GameObject("CustomRayLine");
        lineObj.transform.SetParent(transform);
        lineObj.transform.localPosition = Vector3.zero;
        lineObj.transform.localRotation = Quaternion.identity;

        customLineRenderer = lineObj.AddComponent<LineRenderer>();
        customLineRenderer.startWidth = rayWidth;
        customLineRenderer.endWidth = rayWidth * 0.7f;
        customLineRenderer.positionCount = 2;
        customLineRenderer.useWorldSpace = true;

        Material lineMat = new Material(Shader.Find("Standard"));
        lineMat.EnableKeyword("_EMISSION");
        lineMat.SetColor("_Color", dotColor);
        lineMat.SetColor("_EmissionColor", dotColor * 2f);
        customLineRenderer.material = lineMat;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(dotColor, 0f), new GradientColorKey(dotColor, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.3f, 1f) }
        );
        customLineRenderer.colorGradient = gradient;

        customLineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        customLineRenderer.receiveShadows = false;
    }

    private void CreateStabilizedDot()
    {
        stabilizedDot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        stabilizedDot.name = "StabilizedPointerDot";
        stabilizedDot.transform.localScale = Vector3.one * dotSize;

        Collider col = stabilizedDot.GetComponent<Collider>();
        if (col != null) Destroy(col);

        dotRenderer = stabilizedDot.GetComponent<MeshRenderer>();

        Material dotMat = new Material(Shader.Find("Standard"));
        dotMat.EnableKeyword("_EMISSION");
        dotMat.SetColor("_Color", dotColor);
        dotMat.SetColor("_EmissionColor", dotColor * 5f);
        dotRenderer.material = dotMat;
        dotRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        dotRenderer.receiveShadows = false;

        stabilizedDot.SetActive(false);
    }

    private void Update()
    {
        PerformRaycast();
        UpdateVisuals();

        if (adaptiveStabilization)
        {
            UpdateAdaptiveStabilization();
        }
    }

    private void PerformRaycast()
    {
        Vector3 rayOrigin = transform.position;
        Vector3 rayDirection = transform.forward;

        RaycastHit hit;
        bool hasHit = Physics.Raycast(rayOrigin, rayDirection, out hit, maxRayDistance, raycastMask);

        if (hasHit)
        {
            bool isValidTarget = false;

            switch (detectionMode)
            {
                case DetectionMode.OnlyTarget:
                    isValidTarget = hit.collider.gameObject.name.ToLower().Contains(targetObjectName.ToLower());
                    break;

                case DetectionMode.AllObjects:
                    isValidTarget = true;
                    break;

                case DetectionMode.DefaultLayer:
                    isValidTarget = true;
                    break;
            }

            if (isValidTarget)
            {
                targetHitPoint = hit.point;
                lastValidNormal = hit.normal;

                smoothedHitPoint = StabilizePosition(targetHitPoint);

                isPointingAtTarget = true;
            }
            else
            {
                isPointingAtTarget = false;
            }
        }
        else
        {
            isPointingAtTarget = false;
            isInitialized = false;
        }
    }

    private Vector3 StabilizePosition(Vector3 rawPosition)
    {
        if (!isInitialized)
        {
            for (int i = 0; i < averageFrames; i++)
            {
                positionBuffer[i] = rawPosition;
            }
            smoothedHitPoint = rawPosition;
            lastFramePosition = rawPosition;
            lastRawPosition = rawPosition;
            isInitialized = true;
            return rawPosition;
        }

        // Predictive compensation
        Vector3 predictedPosition = rawPosition;
        if (usePredictiveSmoothing && lastRawPosition != Vector3.zero)
        {
            Vector3 velocity = (rawPosition - lastRawPosition) / Time.deltaTime;
            predictedPosition = rawPosition + velocity * Time.deltaTime * 0.5f;
        }
        lastRawPosition = rawPosition;

        // Weighted moving average
        positionBuffer[bufferIndex] = predictedPosition;
        bufferIndex = (bufferIndex + 1) % averageFrames;

        Vector3 averaged = Vector3.zero;
        float totalWeight = 0f;
        for (int i = 0; i < averageFrames; i++)
        {
            int index = (bufferIndex - 1 - i + averageFrames) % averageFrames;
            float weight = 1f + (float)i / averageFrames;
            averaged += positionBuffer[index] * weight;
            totalWeight += weight;
        }
        averaged /= totalWeight;

        // Dynamic deadzone filtering
        float distance = Vector3.Distance(smoothedHitPoint, averaged);

        float dynamicThreshold = movementThreshold;
        if (velocityMagnitude > 0.1f)
        {
            dynamicThreshold *= 0.3f;
        }

        if (distance < dynamicThreshold)
        {
            return smoothedHitPoint;
        }

        // Adaptive smooth interpolation
        float currentSmoothing = adaptiveStabilization ? dynamicSmoothing : positionSmoothing;

        if (distance > 0.05f)
        {
            currentSmoothing = Mathf.Min(currentSmoothing * 2f, 0.5f);
        }

        Vector3 result = Vector3.Lerp(smoothedHitPoint, averaged, currentSmoothing);

        return result;
    }

    private void UpdateAdaptiveStabilization()
    {
        if (!isInitialized) return;

        velocityMagnitude = Vector3.Distance(smoothedHitPoint, lastFramePosition) / Time.deltaTime;
        lastFramePosition = smoothedHitPoint;

        if (velocityMagnitude < 0.005f)
        {
            dynamicSmoothing = positionSmoothing * 0.2f;
        }
        else if (velocityMagnitude < 0.03f)
        {
            dynamicSmoothing = positionSmoothing * 0.5f;
        }
        else if (velocityMagnitude > 0.2f)
        {
            dynamicSmoothing = positionSmoothing * 1.5f;
        }
        else
        {
            dynamicSmoothing = positionSmoothing;
        }
    }

    private void UpdateVisuals()
    {
        Vector3 rayStart = transform.position;
        Vector3 rayDir = transform.forward;

        customLineRenderer.SetPosition(0, rayStart);
        customLineRenderer.SetPosition(1, rayStart + rayDir * rayDisplayLength);

        if (isPointingAtTarget)
        {
            stabilizedDot.SetActive(true);
            stabilizedDot.transform.position = smoothedHitPoint + lastValidNormal * 0.002f;
            stabilizedDot.transform.rotation = Quaternion.LookRotation(lastValidNormal);
        }
        else
        {
            stabilizedDot.SetActive(false);
        }
    }

    // Public API
    public Vector3 GetStabilizedHitPoint()
    {
        return smoothedHitPoint;
    }

    public bool IsPointingAtTarget()
    {
        return isPointingAtTarget && stabilizedDot.activeSelf;
    }

    public float GetVelocityMagnitude()
    {
        return velocityMagnitude;
    }

    public void ResetStabilization()
    {
        isInitialized = false;
        bufferIndex = 0;
    }

    private void OnDestroy()
    {
        if (stabilizedDot != null)
            Destroy(stabilizedDot);
    }
}