using UnityEngine;
using System.IO;

public class ParticipantIDInput : MonoBehaviour
{
    private ExperimentControl experimentControl;
    private DataLogger dataLogger;
    private ExperimentUIFlow_NoPI uiFlow;

    private void Start()
    {
        experimentControl = FindObjectOfType<ExperimentControl>();
        uiFlow = FindObjectOfType<ExperimentUIFlow_NoPI>();

        if (experimentControl != null)
        {
            dataLogger = experimentControl.GetComponent<DataLogger>();
        }

        // 从配置文件读取被试号
        string participantID = ReadParticipantIDFromFile();

        if (!string.IsNullOrEmpty(participantID))
        {
            // 初始化数据
            if (dataLogger != null)
            {
                dataLogger.BeginSession(participantID);
            }

            if (experimentControl != null)
            {
                experimentControl.SetParticipantID(participantID);
                experimentControl.enabled = true;
            }

            // 启动UI流程
            if (uiFlow != null)
            {
                uiFlow.StartExperiment();
            }

            Debug.Log($"被试号已设置: {participantID}，实验开始");
        }
        else
        {
            Debug.LogError("未找到被试号配置文件participant.txt，程序退出");
            Invoke("QuitApplication", 2f);
        }
    }

    private string ReadParticipantIDFromFile()
    {
        // 在exe同级目录查找participant.txt文件
        string filePath = Path.Combine(Application.dataPath, "..", "participant.txt");

        if (File.Exists(filePath))
        {
            try
            {
                string id = File.ReadAllText(filePath).Trim();
                Debug.Log($"从配置文件读取被试号: {id}");

                // 读取后删除文件，避免下次误用
                File.Delete(filePath);

                return id;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"读取配置文件失败: {e.Message}");
                return "";
            }
        }
        else
        {
            Debug.LogError($"未找到配置文件: {filePath}");
            return "";
        }
    }

    private void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}