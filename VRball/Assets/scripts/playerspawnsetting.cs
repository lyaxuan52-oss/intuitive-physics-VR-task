// Assets/Scripts/XRSpawnAtFloor.cs
using UnityEngine;
using Unity.XR.CoreUtils;

public class XRSpawnAtFloor : MonoBehaviour
{
    public Transform spawnPoint;          // 放在地面上（脚下位置），朝向=初始面朝方向
    public bool alignYawToSpawn = true;   // 是否对齐朝向
    public int waitFrames = 5;            // 等 XR 初始化

    private XROrigin xr;

    private System.Collections.IEnumerator Start()
    {
        xr = GetComponent<XROrigin>();
        if (xr == null) yield break;

        // 统一：请求 Floor 模式，并把 Camera Y Offset 设 0
        xr.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
        xr.CameraYOffset = 0f;

        for (int i = 0; i < Mathf.Max(2, waitFrames); i++) yield return null;
        SnapToSpawn();
    }

    public void SnapToSpawn()
    {
        if (spawnPoint == null || xr == null || xr.Camera == null) return;

        // 可选：对齐水平朝向
        if (alignYawToSpawn)
        {
            Vector3 camF = xr.Camera.transform.forward; camF.y = 0f;
            Vector3 tgtF = spawnPoint.forward; tgtF.y = 0f;
            float yaw = Vector3.SignedAngle(camF, tgtF, Vector3.up);
            xr.RotateAroundCameraUsingOriginUp(yaw);
        }

        // 仅平移 XZ，使“相机”的水平位置=spawnPoint（保留真实身高/地面高度）
        Vector3 camPos = xr.Camera.transform.position;
        Vector3 offset = spawnPoint.position - camPos;
        offset.y = 0f;                      // 不改相机高度
        xr.transform.position += offset;
    }
}