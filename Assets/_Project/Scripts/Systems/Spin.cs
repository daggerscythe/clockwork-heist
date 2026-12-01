using UnityEngine;

// turns steadily around a local axis like a gear in the clockwork
public class Spin : MonoBehaviour
{
    [SerializeField] private float speed = 6f; // degrees per s and negative turns the other way
    [SerializeField] private Vector3 axis = Vector3.forward; // local axis it turns around

    // game time so it slows while aiming and stops in camera pans
    private void Update()
    {
        transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
    }
}