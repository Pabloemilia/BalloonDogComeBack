using UnityEngine;

[ExecuteAlways]
public sealed class RunnerCameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Camera Settings")]
    [SerializeField] private Vector3 offset = new Vector3(-0.09f, 2.016f, -5.32f);
    [SerializeField, Range(0f, 1f)] private float horizontalFollowAmount = 0.15f;
    [SerializeField, Min(0f)] private float followSmoothness = 8f;

    private PlayerFormController form;
    private float flightBlend;

    public void Configure(Transform followTarget)
    {
        target = followTarget;
        SnapToTarget();
    }

    public void SnapToTarget()
    {
        if (target == null)
        {
            return;
        }

        Vector3 targetPosition = target.position + offset;
        targetPosition.x = offset.x + target.position.x * horizontalFollowAmount;
        transform.position = targetPosition;
    }

    public void ApplyWorldShift(Transform shiftedTarget, Vector3 translation)
    {
        if (target == shiftedTarget || (target != null && target.IsChildOf(shiftedTarget)))
            transform.position += translation;
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying) { SnapToTarget(); return; }
        if (target == null)
        {
            return;
        }

        if (form == null || form.transform != target) form = target.GetComponent<PlayerFormController>();
        float flight = form != null && form.IsHelicopterActive ? 1f : 0f;
        flightBlend = Mathf.MoveTowards(flightBlend, flight, Time.deltaTime * (flight > 0f ? 6f : 3f));
        Vector3 targetPosition = target.position + offset;
        targetPosition.z -= 1.35f * flightBlend;
        targetPosition.x = offset.x + target.position.x * Mathf.Lerp(horizontalFollowAmount, .62f, flightBlend);

        float smoothFactor = 1f - Mathf.Exp(-followSmoothness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, targetPosition, smoothFactor);
    }
}
