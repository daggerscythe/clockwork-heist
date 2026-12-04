using UnityEngine;

// circles the main menu camera slowly around the giant roll through its points easing between them so it never seems to stop at any
public class MenuOrbit : MonoBehaviour
{
    [SerializeField] private Transform center; // what the camera circles like the giant roll
    [SerializeField] private Transform[] points; // at least three spots in order around the center that the camera passes facing the way each faces
    [SerializeField] private float lapTime = 80f; // real s for one full circle

    private float firstAngle; // degrees around the center of the first point
    private float direction; // 1 when the points go clockwise seen from above and -1 when they go the other way
    private float[] angles; // degrees from the first point to each point going the way the points go
    private float[] radii; // m from the center to each point seen from above
    private float[] heights; // m each point is above the center
    private float[] turns; // degrees each point looks left or right of the center
    private float[] pitches; // degrees each point looks down and below 0 up
    private float travelled; // degrees gone around since the menu opened

    // reads where each point sits around the center and how it faces
    private void Awake()
    {
        int count = points.Length;
        angles = new float[count];
        radii = new float[count];
        heights = new float[count];
        turns = new float[count];
        pitches = new float[count];

        // the way around is whichever way the first two points are closer
        float[] raw = new float[count];
        for (int i = 0; i < count; i++)
        {
            Vector3 flat = points[i].position - center.position;
            heights[i] = flat.y;
            flat.y = 0f;
            radii[i] = flat.magnitude;
            raw[i] = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            Vector3 look = points[i].forward;
            float towardCenter = Mathf.Atan2(-flat.x, -flat.z) * Mathf.Rad2Deg;
            turns[i] = Mathf.DeltaAngle(towardCenter, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
            pitches[i] = Mathf.DeltaAngle(0f, points[i].eulerAngles.x);
        }
        firstAngle = raw[0];
        direction = Mathf.DeltaAngle(raw[0], raw[1]) >= 0f ? 1f : -1f;
        for (int i = 1; i < count; i++) angles[i] = angles[i - 1] + Mathf.Repeat(direction * (raw[i] - raw[i - 1]), 360f);
        Place();
    }

    // real time so it keeps the same pace whatever the time scale
    private void Update()
    {
        travelled = Mathf.Repeat(travelled + 360f * Time.unscaledDeltaTime / lapTime, 360f);
        Place();
    }

    // puts the camera on the circle at how far it has gone and turns it the way the nearby points face
    private void Place()
    {
        float angle = (firstAngle + direction * travelled) * Mathf.Deg2Rad;
        Vector3 flat = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * Smooth(radii, travelled);
        transform.position = center.position + flat + Vector3.up * Smooth(heights, travelled);
        float towardCenter = Mathf.Atan2(-flat.x, -flat.z) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(Smooth(pitches, travelled), towardCenter + Smooth(turns, travelled), 0f);
    }

    // a value at a spot on the circle that passes through every point's value with no corner at any of them
    private float Smooth(float[] values, float at)
    {
        int count = values.Length;
        int from = count - 1;
        while (angles[from] > at) from--;
        int to = (from + 1) % count;
        float span = (to == 0 ? 360f : angles[to]) - angles[from];
        float t = (at - angles[from]) / span;

        // cubic ease that leaves each point as fast as its neighbours say it should
        float t2 = t * t;
        float t3 = t2 * t;
        return (2f * t3 - 3f * t2 + 1f) * values[from] + (t3 - 2f * t2 + t) * Slope(values, from) * span
            + (3f * t2 - 2f * t3) * values[to] + (t3 - t2) * Slope(values, to) * span;
    }

    // how fast a value changes per degree at a point from the points on either side of it
    private float Slope(float[] values, int i)
    {
        int count = values.Length;
        int before = (i + count - 1) % count;
        int after = (i + 1) % count;
        float gap = Mathf.Repeat(angles[after] - angles[before], 360f);
        return (values[after] - values[before]) / gap;
    }
}