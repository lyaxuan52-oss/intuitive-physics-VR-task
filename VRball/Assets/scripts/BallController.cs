using UnityEngine;
using UnityEngine.XR;
using System.Collections.Generic;

public class BallController : MonoBehaviour
{
    [Header("实验参数")]
    public float targetDistance = 0f;
    [Range(0f, 1f)] public float visiblePercentage = 0.6f;

    [Header("线性阻尼")]
    public float linearDrag = 0.10f;

    [Header("速度参数 (m/s)")]
    public Vector2 depthSpeedRange = new Vector2(35f, 50f);
    public Vector2 horizontalSpeedRange = new Vector2(-1.2f, 1.2f);
    public Vector2 verticalSpeedRange = new Vector2(0.8f, 3.0f);

    [Header("引用")]
    public Transform ballLauncher;

    [Header("边界反弹设置")]
    public float floorY = 0f;
    public float ceilingY = 10f;
    public float leftWallX = -5f;
    public float rightWallX = 5f;
    [Range(0f, 1f)] public float bounceDamping = 0.8f;

    [Header("VR输入")]
    public XRNode rightHandNode = XRNode.RightHand;

    public event System.Action OnBallHidden;
    public event System.Action OnHitTarget;
    public event System.Action OnPredictionMade;

    public Vector3 FinalPosition => finalPositionSurface;
    public Vector3 initialVelocity;

    [HideInInspector] public bool ballVisible = true;
    [HideInInspector] public bool hasHitTarget = false;

    private Rigidbody rb;
    private SphereCollider sphereCollider;
    private Renderer visualRenderer;
    private LineRenderer trajectoryRenderer;
    private GameObject predictionMarker;
    private GameObject finalPositionMarker;

    private readonly List<Vector3> trajectoryPoints = new List<Vector3>();

    private Vector3 startPosition;
    private Vector3 finalPositionSurface;
    private Vector3 finalPositionCenter;
    private float distanceToHide;
    private bool isMoving = false;
    private bool hasPredicted = false;

    private Vector3 pos, vel;
    private float Radius => sphereCollider != null ? sphereCollider.radius : 0.1f;
    private float StopZ => targetDistance + Radius;

    private InputDevice rightController;
    private bool triggerWasPressed = false;

    private float ballLaunchTime;
    private float ballHiddenTime;
    private float predictionTime;

    private ExperimentControl experimentControl;
    private DataLogger dataLogger;

    private void Start()
    {
        sphereCollider = GetComponent<SphereCollider>();
        if (sphereCollider == null) sphereCollider = gameObject.AddComponent<SphereCollider>();
        sphereCollider.radius = 0.1f;

        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.detectCollisions = false;
        rb.useGravity = false;

        visualRenderer = GetComponent<Renderer>();
        if (visualRenderer != null)
        {
            visualRenderer.enabled = false;
        }

        CreateTrajectoryRenderer();
        CreateMarkers();

        transform.position = new Vector3(0f, -100f, 0f);
        ballVisible = false;
        hasHitTarget = false;
        isMoving = false;

        experimentControl = FindObjectOfType<ExperimentControl>();
        if (experimentControl != null)
        {
            dataLogger = experimentControl.GetComponent<DataLogger>();
        }
    }

    private void CreateTrajectoryRenderer()
    {
        var go = new GameObject("TrajectoryLine");
        go.transform.SetParent(transform.parent, false);
        trajectoryRenderer = go.AddComponent<LineRenderer>();
        trajectoryRenderer.material = new Material(Shader.Find("Sprites/Default"));
        trajectoryRenderer.startWidth = 0.03f;
        trajectoryRenderer.endWidth = 0.03f;
        trajectoryRenderer.startColor = Color.yellow;
        trajectoryRenderer.endColor = Color.yellow;
        trajectoryRenderer.positionCount = 0;
    }

    private void CreateMarkers()
    {
        predictionMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        predictionMarker.name = "PredictionMarker";
        predictionMarker.transform.localScale = Vector3.one * 0.15f;
        predictionMarker.GetComponent<Renderer>().material.color = Color.red;
        Destroy(predictionMarker.GetComponent<Collider>());
        predictionMarker.SetActive(false);

        finalPositionMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        finalPositionMarker.name = "FinalPositionMarker";
        finalPositionMarker.transform.localScale = Vector3.one * 0.15f;
        finalPositionMarker.GetComponent<Renderer>().material.color = Color.green;
        Destroy(finalPositionMarker.GetComponent<Collider>());
        finalPositionMarker.SetActive(false);
    }

    private void Update()
    {
        if (isMoving)
        {
            float len = 0f;
            for (int i = 1; i < trajectoryPoints.Count; i++)
                len += Vector3.Distance(trajectoryPoints[i - 1], trajectoryPoints[i]);

            if (ballVisible && len >= distanceToHide)
            {
                if (visualRenderer != null) visualRenderer.enabled = false;
                ballVisible = false;
                ballHiddenTime = Time.time;
                OnBallHidden?.Invoke();
            }
        }

        if (hasHitTarget && !hasPredicted)
        {
            if (!rightController.isValid)
                rightController = InputDevices.GetDeviceAtXRNode(rightHandNode);

            bool triggerPressed = false;
            if (rightController.isValid)
            {
                rightController.TryGetFeatureValue(CommonUsages.triggerButton, out triggerPressed);
            }

            if (triggerPressed && !triggerWasPressed)
            {
                Transform rightHandTransform = null;
                GameObject rightHand = GameObject.Find("Right Controller");
                if (rightHand != null)
                {
                    rightHandTransform = rightHand.transform;
                }

                if (rightHandTransform != null)
                {
                    Ray ray = new Ray(rightHandTransform.position, rightHandTransform.forward);
                    RaycastHit hit;

                    if (Physics.Raycast(ray, out hit, 50f))
                    {
                        if (hit.collider.gameObject.name.ToLower().Contains("target"))
                        {
                            RecordPrediction(hit.point);
                        }
                    }
                }
            }

            triggerWasPressed = triggerPressed;
        }
    }

    private void FixedUpdate()
    {
        if (!isMoving) return;

        float dt = Time.fixedDeltaTime;
        Vector3 gravity = new Vector3(0f, -9.81f, 0f);
        Vector3 dragForce = -linearDrag * vel;
        Vector3 accel = gravity + dragForce;

        vel += accel * dt;
        pos += vel * dt;

        if (pos.x - Radius < leftWallX)
        {
            pos.x = leftWallX + Radius;
            vel.x = Mathf.Abs(vel.x) * bounceDamping;
        }
        else if (pos.x + Radius > rightWallX)
        {
            pos.x = rightWallX - Radius;
            vel.x = -Mathf.Abs(vel.x) * bounceDamping;
        }

        if (pos.y - Radius < floorY)
        {
            pos.y = floorY + Radius;
            vel.y = Mathf.Abs(vel.y) * bounceDamping;
        }
        else if (pos.y + Radius > ceilingY)
        {
            pos.y = ceilingY - Radius;
            vel.y = -Mathf.Abs(vel.y) * bounceDamping;
        }

        transform.position = pos;
        trajectoryPoints.Add(pos);

        if (pos.z <= StopZ && !hasHitTarget)
        {
            pos.z = StopZ;
            transform.position = pos;
            vel = Vector3.zero;
            isMoving = false;
            hasHitTarget = true;

            finalPositionCenter = pos;
            finalPositionSurface = new Vector3(pos.x, pos.y, targetDistance);

            OnHitTarget?.Invoke();
        }
    }

    public void LaunchBall()
    {
        ResetVisual();

        if (ballLauncher == null)
        {
            Debug.LogError("ballLauncher 未设置");
            return;
        }

        startPosition = ballLauncher.position;
        transform.position = startPosition;

        float vx = UnityEngine.Random.Range(horizontalSpeedRange.x, horizontalSpeedRange.y);
        float vy = UnityEngine.Random.Range(verticalSpeedRange.x, verticalSpeedRange.y);
        float vz = -Mathf.Abs(UnityEngine.Random.Range(depthSpeedRange.x, depthSpeedRange.y));

        initialVelocity = new Vector3(vx, vy, vz);
        pos = startPosition;
        vel = initialVelocity;

        trajectoryPoints.Clear();
        trajectoryPoints.Add(startPosition);

        float totalDist = Vector3.Distance(startPosition, new Vector3(startPosition.x, startPosition.y, targetDistance));
        distanceToHide = totalDist * visiblePercentage;

        isMoving = true;
        ballVisible = true;
        hasHitTarget = false;
        hasPredicted = false;
        triggerWasPressed = false;

        ballLaunchTime = Time.time;

        if (visualRenderer != null) visualRenderer.enabled = true;

        Debug.Log($"发射小球 | 初速度: {initialVelocity} | 隐藏距离: {distanceToHide:F2}m");
    }

    public void RecordPrediction(Vector3 worldPos)
    {
        if (hasPredicted) return;

        hasPredicted = true;
        predictionTime = Time.time;

        Vector3 predPos = new Vector3(worldPos.x, worldPos.y, targetDistance);

        if (predictionMarker != null)
        {
            predictionMarker.transform.position = predPos;
            predictionMarker.SetActive(true);
        }

        if (finalPositionMarker != null)
        {
            finalPositionMarker.transform.position = finalPositionSurface;
            finalPositionMarker.SetActive(true);
        }

        if (trajectoryRenderer != null && trajectoryPoints.Count > 0)
        {
            trajectoryRenderer.positionCount = trajectoryPoints.Count;
            trajectoryRenderer.SetPositions(trajectoryPoints.ToArray());
        }

        float error = Vector3.Distance(predPos, finalPositionSurface);
        Debug.Log($"预测完成 | 预测位置: {predPos} | 实际位置: {finalPositionSurface} | 误差: {error:F3}m");

        // 记录数据（仅正式阶段）
        if (experimentControl != null && dataLogger != null)
        {
            string phase = experimentControl.GetCurrentPhase();
            if (phase == "formal")
            {
                float reactionTime = ballHiddenTime - ballLaunchTime;
                float arrivalTime = predictionTime - ballLaunchTime;

                dataLogger.AppendTrial(
                    experimentControl.GetParticipantID(),
                    experimentControl.GetCurrentTrial(),
                    predPos,
                    finalPositionSurface,
                    reactionTime,
                    arrivalTime,
                    initialVelocity,
                    Time.time,
                    phase
                );

                dataLogger.CachePrediction(predPos);
            }
        }

        OnPredictionMade?.Invoke();
    }

    private void ResetVisual()
    {
        isMoving = false;
        ballVisible = false;
        hasHitTarget = false;
        hasPredicted = false;
        if (visualRenderer) visualRenderer.enabled = false;
        if (trajectoryRenderer) trajectoryRenderer.positionCount = 0;
        if (predictionMarker) predictionMarker.SetActive(false);
        if (finalPositionMarker) finalPositionMarker.SetActive(false);
        trajectoryPoints.Clear();
        triggerWasPressed = false;
    }
}