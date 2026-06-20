using UnityEngine;

public class RestaurantVerticalCameraFollow : MonoBehaviour
{
    public enum FollowMode
    {
        AlwaysFollow,
        DeadZone,
        CenterUntilBounds
    }

    [Header("Target")]
    public Transform target;

    [Header("Follow")]
    public FollowMode followMode = FollowMode.CenterUntilBounds;
    public bool followYOnly = true;
    public float smoothTime = 0.12f;
    public Vector3 offset = new Vector3(0f, 0f, -10f);

    [Header("Dead Zone")]
    public float deadZoneHeight = 3f;

    [Header("Bounds")]
    public bool useYBounds = true;
    public float minY = -10f;
    public float maxY = 10f;

    [Header("Fixed Axis")]
    public bool keepStartX = true;
    public bool keepStartZ = true;

    private Vector3 velocity;
    private float startX;
    private float startZ;

    private void Awake()
    {
        startX = transform.position.x;
        startZ = transform.position.z;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 desiredPosition = target.position + offset;
        desiredPosition.y = GetDesiredY(desiredPosition.y);

        if (followYOnly)
        {
            desiredPosition.x = keepStartX ? startX : transform.position.x;
            desiredPosition.z = keepStartZ ? startZ : transform.position.z;
        }
        else
        {
            if (keepStartX)
            {
                desiredPosition.x = startX;
            }

            if (keepStartZ)
            {
                desiredPosition.z = startZ;
            }
        }

        if (useYBounds)
        {
            desiredPosition.y = Mathf.Clamp(desiredPosition.y, minY, maxY);
        }

        if (smoothTime <= 0f)
        {
            transform.position = desiredPosition;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
        }
    }

    private float GetDesiredY(float targetY)
    {
        if (followMode == FollowMode.AlwaysFollow ||
            followMode == FollowMode.CenterUntilBounds)
        {
            return targetY;
        }

        float halfDeadZone = Mathf.Max(0f, deadZoneHeight) * 0.5f;
        float upperLimit = transform.position.y + halfDeadZone;
        float lowerLimit = transform.position.y - halfDeadZone;

        if (targetY > upperLimit)
        {
            return targetY - halfDeadZone;
        }

        if (targetY < lowerLimit)
        {
            return targetY + halfDeadZone;
        }

        return transform.position.y;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 center = transform.position;
        Vector3 top = center + Vector3.up * (deadZoneHeight * 0.5f);
        Vector3 bottom = center - Vector3.up * (deadZoneHeight * 0.5f);
        Gizmos.DrawLine(new Vector3(center.x - 5f, top.y, center.z), new Vector3(center.x + 5f, top.y, center.z));
        Gizmos.DrawLine(new Vector3(center.x - 5f, bottom.y, center.z), new Vector3(center.x + 5f, bottom.y, center.z));
    }
}
