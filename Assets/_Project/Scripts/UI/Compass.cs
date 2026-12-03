using UnityEngine;

// turns the red needle on the hud compass so it always points north along the world z axis
public class Compass : MonoBehaviour
{
    [SerializeField] private RectTransform needle; // red triangle that points up while the player faces north

    private Transform view; // the player camera

    // find the camera the player looks through
    private void Start()
    {
        view = Camera.main.transform;
    }

    // facing north leaves the needle up and turning right swings it left
    private void LateUpdate()
    {
        needle.localEulerAngles = new Vector3(0f, 0f, view.eulerAngles.y);
    }
}