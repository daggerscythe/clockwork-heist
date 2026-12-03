using System.Globalization;
using UnityEngine;

// one line of saved values for the continue save written and read back in the same order
public class StateText
{
    private readonly string[] parts; // the values one by one
    private int next; // the value read next

    // splits a line made by join
    public StateText(string text)
    {
        parts = text.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
    }

    // joins values into one line with numbers written the same way on every computer
    public static string Join(params object[] values)
    {
        string[] texts = new string[values.Length];
        for (int i = 0; i < values.Length; i++) texts[i] = Write(values[i]);
        return string.Join(" ", texts);
    }

    // one value as text with yes or no as 1 or 0 and positions rotations and lists as their parts
    private static string Write(object value)
    {
        switch (value)
        {
            case bool on: return on ? "1" : "0";
            case float number: return number.ToString("R", CultureInfo.InvariantCulture);
            case Vector3 v: return Join(v.x, v.y, v.z);
            case Quaternion q: return Join(q.x, q.y, q.z, q.w);
            case int[] list: return string.Join(" ", list);
            default: return System.Convert.ToString(value, CultureInfo.InvariantCulture);
        }
    }

    // the next whole number
    public int Int()
    {
        return int.Parse(parts[next++], CultureInfo.InvariantCulture);
    }

    // the next number
    public float Float()
    {
        return float.Parse(parts[next++], CultureInfo.InvariantCulture);
    }

    // the next yes or no
    public bool Bool()
    {
        return parts[next++] == "1";
    }

    // the next position
    public Vector3 Vector()
    {
        return new Vector3(Float(), Float(), Float());
    }

    // the next rotation
    public Quaternion Rotation()
    {
        return new Quaternion(Float(), Float(), Float(), Float());
    }

    // every value that is left
    public string[] Rest()
    {
        string[] rest = new string[parts.Length - next];
        System.Array.Copy(parts, next, rest, 0, rest.Length);
        next = parts.Length;
        return rest;
    }
}