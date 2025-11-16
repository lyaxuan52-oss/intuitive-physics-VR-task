using System.IO;
using System.Text;
using UnityEngine;

public class DataLogger : MonoBehaviour
{
    [Header("文件设置")]
    public string filePrefix = "VRPhysics";

    [Header("缓存（供外部读取）")]
    public Vector3 LastPredictedPoint;

    private string RootDir
    {
        get
        {
#if UNITY_EDITOR
            string path = Path.Combine(Application.dataPath, "..", "Data");
#else
            string path = Path.Combine(Application.dataPath, "VRball_Data");
#endif
            return Path.GetFullPath(path);
        }
    }

    private string _filePath;
    private bool _headerWritten;
    private int _trialAutoIndex = 0;
    private bool _sessionStarted = false;

    private void Start()
    {
        if (!Directory.Exists(RootDir))
        {
            Directory.CreateDirectory(RootDir);
            Debug.Log($"创建数据目录: {RootDir}");
        }
    }

    public void BeginSession(string participantId)
    {
        string stamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string fileName = $"{filePrefix}_{participantId}_{stamp}.csv";
        _filePath = Path.Combine(RootDir, fileName);
        _headerWritten = false;
        _trialAutoIndex = 0;
        _sessionStarted = true;

        try
        {
            EnsureHeader();
            Debug.Log($"数据文件已创建: {_filePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"创建数据文件失败: {e.Message}");
        }
    }

    private void EnsureHeader()
    {
        if (_headerWritten) return;
        var sb = new StringBuilder();
        sb.AppendLine("participant,phase,trial,px,py,pz,ax,ay,az,RT,AT,vx,vy,vz,writeTime");

        try
        {
            File.WriteAllText(_filePath, sb.ToString(), Encoding.UTF8);
            _headerWritten = true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"写入表头失败: {e.Message}");
        }
    }

    public void AppendTrial(
        string participantId,
        int externalTrialIndex,
        Vector3 predicted,
        Vector3 actual,
        float reactionTime,
        float arrivalTime,
        Vector3 initialVelocity,
        float writeTime,
        string phase)
    {
        if (!_sessionStarted)
        {
            Debug.LogWarning("数据记录未开始，跳过此试次");
            return;
        }

        if (string.IsNullOrEmpty(_filePath))
        {
            Debug.LogError("数据文件路径为空！请先调用BeginSession()");
            return;
        }

        EnsureHeader();

        int trialIndex = ++_trialAutoIndex;
        var line = string.Format(
            System.Globalization.CultureInfo.InvariantCulture,
            "{0},{1},{2},{3:F4},{4:F4},{5:F4},{6:F4},{7:F4},{8:F4},{9:F4},{10:F4},{11:F4},{12:F4},{13:F4},{14:F3}\n",
            participantId, phase, trialIndex,
            predicted.x, predicted.y, predicted.z,
            actual.x, actual.y, actual.z,
            reactionTime, arrivalTime,
            initialVelocity.x, initialVelocity.y, initialVelocity.z,
            writeTime
        );

        try
        {
            File.AppendAllText(_filePath, line, Encoding.UTF8);
            Debug.Log($"试次 {trialIndex} 数据已写入文件 ({phase})");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"写入数据失败: {e.Message}");
        }
    }

    public void CachePrediction(Vector3 p)
    {
        LastPredictedPoint = p;
    }

    public void ForceSave()
    {
        if (_sessionStarted)
        {
            Debug.Log("数据已实时保存");
        }
    }

    private void OnApplicationQuit()
    {
        ForceSave();
    }

    private void OnDestroy()
    {
        ForceSave();
    }
}