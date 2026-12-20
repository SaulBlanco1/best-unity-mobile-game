using UnityEngine;

public sealed class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.16f;
    [SerializeField] private float minX;
    [SerializeField] private float maxX = 37f;

    private float velocityX;

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 position = transform.position;
        float targetX = Mathf.Clamp(target.position.x, minX, maxX);
        position.x = Mathf.SmoothDamp(position.x, targetX, ref velocityX, smoothTime);
        transform.position = position;
    }
}
