using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// the continue save on disk with the floor the checkpoint spot the upgrades and every saved object the way it was at the checkpoint
public static class SaveFile
{
    private const string Key = "save"; // player prefs key the save is kept under
    private const int Version = 2; // goes up whenever what is saved changes so an older save is never read

    // everything written to disk
    [System.Serializable]
    private class Data
    {
        public int version; // the version the save was written by
        public string scene; // floor the checkpoint is on
        public Vector3 position; // where the player comes back
        public Quaternion rotation; // which way the player faces there
        public string nextFloor; // floor the shop leads to
        public int[] upgrades; // shop upgrade tiers in upgrade order
        public bool[] taught; // gadgets whose tutorial card showed in Ability order
        public List<string> ids = new List<string>(); // every saved object on the floor
        public List<string> states = new List<string>(); // the state of each one in the same order
    }

    private static Data continuing; // the save being continued until its floor has loaded

    // true while there is a game to continue that this version of the game can read
    public static bool Exists => PlayerPrefs.HasKey(Key) && Read().version == Version;

    // writes the floor the spot the upgrades and every object in the loaded scene that keeps a state
    public static void Write(Vector3 position, Quaternion rotation)
    {
        Data data = new Data
        {
            version = Version,
            scene = SceneManager.GetActiveScene().name,
            position = position,
            rotation = rotation,
            nextFloor = RunState.NextFloor,
            upgrades = RunState.Upgrades,
            taught = RunState.Taught,
        };
        foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!(behaviour is IContinueState state)) continue;
            data.ids.Add(IdOf(behaviour));
            data.states.Add(state.SaveText());
        }
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    // a new game or the end of the run throws the save away
    public static void Delete()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
        continuing = null;
    }

    // the continue button reads the save hands the upgrades back to the run and gives the floor to load
    public static string StartContinue()
    {
        continuing = Read();
        RunState.Resume(continuing.upgrades, continuing.nextFloor, continuing.taught);
        return continuing.scene;
    }

    // the save on disk as it was written
    private static Data Read()
    {
        return JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key));
    }

    // on a continued floor puts every saved object back and gives the player spot or false on a normal start
    public static bool LoadInto(out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;
        if (continuing == null || continuing.scene != SceneManager.GetActiveScene().name) return false;

        foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!(behaviour is IContinueState state)) continue;
            int index = continuing.ids.IndexOf(IdOf(behaviour));
            if (index < 0) continue;

            // the line becomes the checkpoint state and a restore puts it in place like after a game over
            state.LoadText(continuing.states[index]);
            if (behaviour is ICheckpointState checkpoint) checkpoint.RestoreState();
        }

        position = continuing.position;
        rotation = continuing.rotation;
        continuing = null;
        return true;
    }

    // where an object sits in its scene as child numbers from the root plus its script which is the same every time the scene loads
    public static string IdOf(Component component)
    {
        Transform t = component.transform;
        string id = t.GetSiblingIndex() + ":" + component.GetType().Name;
        while (t.parent != null)
        {
            t = t.parent;
            id = t.GetSiblingIndex() + "/" + id;
        }
        return id;
    }

    // the ids of some guards in one line for a list of known bodies
    public static string IdsOf(IEnumerable<EnemyHealth> guards)
    {
        List<string> ids = new List<string>();
        foreach (EnemyHealth guard in guards) ids.Add(IdOf(guard));
        return string.Join(" ", ids);
    }

    // the guards with these ids on the loaded floor
    public static List<EnemyHealth> GuardsWithIds(string[] ids)
    {
        List<EnemyHealth> guards = new List<EnemyHealth>();
        foreach (EnemyHealth guard in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (System.Array.IndexOf(ids, IdOf(guard)) >= 0) guards.Add(guard);
        return guards;
    }
}