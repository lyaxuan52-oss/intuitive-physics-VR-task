using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ExperimentUIFlow_NoPI : MonoBehaviour
{
    [Header("依赖")]
    [SerializeField] private ExperimentControl experiment;

    [Header("UI")]
    public GameObject panelStart;
    public Button btnStartGame;

    public GameObject panelInstructions;
    public Button btnContinue;

    public GameObject panelPracticeDone;
    public Button btnBeginFormal;

    public GameObject panelFormalFinished;

    public TextMeshProUGUI trialCounterText;

    private Canvas canvas;

    private void Awake()
    {
        if (experiment == null) experiment = FindObjectOfType<ExperimentControl>(true);

        canvas = GetComponent<Canvas>();
        if (canvas != null && canvas.renderMode == RenderMode.WorldSpace && canvas.worldCamera == null && Camera.main != null)
            canvas.worldCamera = Camera.main;

        SetActive(panelStart, true);
        SetActive(panelInstructions, false);
        SetActive(panelPracticeDone, false);
        SetActive(panelFormalFinished, false);
        if (trialCounterText != null) trialCounterText.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (btnStartGame != null)
        {
            btnStartGame.onClick.RemoveAllListeners();
            btnStartGame.onClick.AddListener(OnStartClicked);
        }
        if (btnContinue != null)
        {
            btnContinue.onClick.RemoveAllListeners();
            btnContinue.onClick.AddListener(OnContinueClicked);
        }
        if (btnBeginFormal != null)
        {
            btnBeginFormal.onClick.RemoveAllListeners();
            btnBeginFormal.onClick.AddListener(OnBeginFormalClicked);
        }
    }

    // 新增：用于被试号输入后启动实验
    public void StartExperiment()
    {
        SetActive(panelStart, true);
    }

    public void OnStartClicked()
    {
        SetActive(panelStart, false);
        SetActive(panelInstructions, true);
    }

    public void OnContinueClicked()
    {
        if (experiment == null) experiment = FindObjectOfType<ExperimentControl>(true);

        SetActive(panelInstructions, false);
        if (trialCounterText != null) trialCounterText.gameObject.SetActive(false);

        if (experiment != null)
        {
            experiment.BeginPractice();
        }
    }

    public void OnBeginFormalClicked()
    {
        if (experiment == null) experiment = FindObjectOfType<ExperimentControl>(true);

        SetActive(panelPracticeDone, false);
        if (trialCounterText != null)
        {
            trialCounterText.gameObject.SetActive(true);
            trialCounterText.text = "1/150";
        }

        if (experiment != null)
        {
            experiment.BeginFormal();
        }
    }

    public void UpdateFormalCounter(int current, int total)
    {
        if (trialCounterText == null) return;
        trialCounterText.gameObject.SetActive(true);
        trialCounterText.text = $"{current}/{total}";
    }

    public void ShowPracticeDone()
    {
        SetActive(panelPracticeDone, true);
        if (trialCounterText != null) trialCounterText.gameObject.SetActive(false);
    }

    public void ShowFormalFinished()
    {
        if (trialCounterText != null) trialCounterText.gameObject.SetActive(false);
        SetActive(panelFormalFinished, true);
    }

    private void SetActive(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }
}