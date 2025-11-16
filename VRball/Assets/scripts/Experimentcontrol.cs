using UnityEngine;
using UnityEngine.XR;

public class ExperimentControl : MonoBehaviour
{
    [Header("实验参数")]
    public int practiceTrials = 10;
    public int formalTrials = 150;

    [Header("引用")]
    public BallController ballController;
    public ExperimentUIFlow_NoPI uiFlow;

    [Header("VR输入")]
    public XRNode rightHandNode = XRNode.RightHand;

    private enum ExperimentPhase { NotStarted, Practice, Formal, Finished }
    private ExperimentPhase currentPhase = ExperimentPhase.NotStarted;

    private int currentTrial = 0;
    private bool waitingForGrip = false;
    private InputDevice rightController;
    private bool gripWasPressed = false;

    private string participantID = "";

    private void Start()
    {
        if (ballController != null)
        {
            ballController.OnPredictionMade += OnPredictionMade;
        }
    }

    private void Update()
    {
        // Q键退出功能
        if (Input.GetKeyDown(KeyCode.Q))
        {
            Debug.Log("检测到Q键，退出程序");
            QuitExperiment();
            return;
        }

        if (waitingForGrip)
        {
            if (!rightController.isValid)
                rightController = InputDevices.GetDeviceAtXRNode(rightHandNode);

            bool gripPressed = false;
            if (rightController.isValid)
            {
                rightController.TryGetFeatureValue(CommonUsages.gripButton, out gripPressed);
            }

            if (gripPressed && !gripWasPressed)
            {
                waitingForGrip = false;
                currentTrial = 1;

                if (currentPhase == ExperimentPhase.Practice)
                {
                    Debug.Log($"[练习] 试次 {currentTrial}/{practiceTrials}");
                }
                else if (currentPhase == ExperimentPhase.Formal)
                {
                    Debug.Log($"[正式] 试次 {currentTrial}/{formalTrials}");
                    if (uiFlow != null)
                    {
                        uiFlow.UpdateFormalCounter(currentTrial, formalTrials);
                    }
                }

                ballController.LaunchBall();
            }

            gripWasPressed = gripPressed;
        }
    }

    public void SetParticipantID(string id)
    {
        participantID = id;
        Debug.Log($"ExperimentControl 接收到被试号: {participantID}");
    }

    public string GetParticipantID()
    {
        return participantID;
    }

    public int GetCurrentTrial()
    {
        return currentTrial;
    }

    public string GetCurrentPhase()
    {
        if (currentPhase == ExperimentPhase.Practice)
            return "practice";
        else if (currentPhase == ExperimentPhase.Formal)
            return "formal";
        else
            return "unknown";
    }

    public void BeginPractice()
    {
        currentPhase = ExperimentPhase.Practice;
        currentTrial = 0;
        waitingForGrip = true;
        gripWasPressed = false;

        Debug.Log($"=== 进入练习阶段 === 共 {practiceTrials} 次，请按右手握把开始");
    }

    public void BeginFormal()
    {
        currentPhase = ExperimentPhase.Formal;
        currentTrial = 0;
        waitingForGrip = true;
        gripWasPressed = false;

        Debug.Log($"=== 进入正式实验 === 共 {formalTrials} 次，请按右手握把开始");
    }

    private void OnPredictionMade()
    {
        if (currentPhase == ExperimentPhase.Practice)
        {
            if (currentTrial < practiceTrials)
            {
                currentTrial++;
                Debug.Log($"[练习] 试次 {currentTrial}/{practiceTrials}");
                Invoke("LaunchNextBall", 2f);
            }
            else
            {
                Debug.Log("=== 练习阶段完成 ===");
                if (uiFlow != null)
                {
                    uiFlow.ShowPracticeDone();
                }
            }
        }
        else if (currentPhase == ExperimentPhase.Formal)
        {
            if (currentTrial < formalTrials)
            {
                currentTrial++;
                Debug.Log($"[正式] 试次 {currentTrial}/{formalTrials}");
                if (uiFlow != null)
                {
                    uiFlow.UpdateFormalCounter(currentTrial, formalTrials);
                }
                Invoke("LaunchNextBall", 2f);
            }
            else
            {
                Debug.Log("=== 正式实验完成 ===");
                currentPhase = ExperimentPhase.Finished;
                if (uiFlow != null)
                {
                    uiFlow.ShowFormalFinished();
                }
                Invoke("QuitExperiment", 3f);
            }
        }
    }

    private void QuitExperiment()
    {
        // 确保数据已保存
        DataLogger dataLogger = GetComponent<DataLogger>();
        if (dataLogger != null)
        {
            dataLogger.ForceSave();
        }

        Debug.Log("实验结束，退出程序");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LaunchNextBall()
    {
        ballController.LaunchBall();
    }

    private void OnDestroy()
    {
        if (ballController != null)
        {
            ballController.OnPredictionMade -= OnPredictionMade;
        }
    }

    private void OnApplicationQuit()
    {
        // 程序退出时确保数据保存
        DataLogger dataLogger = GetComponent<DataLogger>();
        if (dataLogger != null)
        {
            dataLogger.ForceSave();
        }
    }
}