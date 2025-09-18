using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    public Transform playerTransform;
    public Vector3 offset = new Vector3(0, 0, -10);

    // 플레이어가 화면 중앙에서 이 거리 이상 벗어나면 카메라가 움직임
    public float xMargin = 1f;
    public float yMargin = 1f;

    // 카메라가 따라가는 속도 (부드럽게 이동)
    public float smoothSpeed = 0.2f;

    void LateUpdate()
    {
        if (playerTransform == null)
            return;

        Vector3 desiredPosition = playerTransform.position + offset;
        Vector3 currentPosition = transform.position;

        // x축 거리 차이가 margin 이상일 때만 따라감
        if (Mathf.Abs(currentPosition.x - desiredPosition.x) > xMargin)
        {
            currentPosition.x = Mathf.Lerp(currentPosition.x, desiredPosition.x, smoothSpeed);
        }

        // y축 거리 차이가 margin 이상일 때만 따라감
        if (Mathf.Abs(currentPosition.y - desiredPosition.y) > yMargin)
        {
            currentPosition.y = Mathf.Lerp(currentPosition.y, desiredPosition.y, smoothSpeed);
        }

        transform.position = currentPosition;
    }
}
