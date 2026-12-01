using UnityEngine;

// swings back and forth around its pivot like a clock pendulum
public class Pendulum : MonoBehaviour
{
    [SerializeField] private float swingAngle = 36f; // degrees each way from hanging straight down
    [SerializeField] private float period = 8f; // s for one swing there and back
    [SerializeField] private Vector3 axis = Vector3.right; // local axis it swings around

    private Quaternion restRotation; // hanging straight down

    // remember the resting pose
    private void Awake()
    {
        restRotation = transform.localRotation;
    }

    // game time so it slows while aiming and stops in camera pans
    private void Update()
    {
        float angle = swingAngle * Mathf.Sin(Time.time * 2f * Mathf.PI / period);
        transform.localRotation = restRotation * Quaternion.AngleAxis(angle, axis);
    }
}