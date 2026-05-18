using UnityEngine;

/// <summary>
/// Deadzone-box follow camera. Direct port of Godot FollowCamera.cs.
/// The camera only moves when the player exits a central dead zone.
/// </summary>
public class FollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField][Range(0f, 1f)] private float boundaryPercentage = 0.3f;
    [SerializeField] private float cameraSpeed = 5f;

    private Vector3 _targetPosition;
    private Camera  _cam;

    private void Awake()
    {
        _cam            = GetComponent<Camera>();
        _targetPosition = transform.position;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target != null)
        {
            var pos = target.position;
            pos.z              = transform.position.z;
            transform.position = pos;
            _targetPosition    = pos;
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        float height    = _cam.orthographicSize * 2f;
        float width     = height * _cam.aspect;
        float halfBndX  = width  * boundaryPercentage * 0.5f;
        float halfBndY  = height * boundaryPercentage * 0.5f;

        Vector3 playerPos  = target.position;
        Vector3 camPos     = transform.position;

        if (playerPos.x > camPos.x + halfBndX)
            _targetPosition.x = playerPos.x - halfBndX;
        else if (playerPos.x < camPos.x - halfBndX)
            _targetPosition.x = playerPos.x + halfBndX;

        if (playerPos.y > camPos.y + halfBndY)
            _targetPosition.y = playerPos.y - halfBndY;
        else if (playerPos.y < camPos.y - halfBndY)
            _targetPosition.y = playerPos.y + halfBndY;

        _targetPosition.z  = transform.position.z; // keep Z constant
        transform.position = Vector3.Lerp(transform.position, _targetPosition, cameraSpeed * Time.deltaTime);
    }
}
