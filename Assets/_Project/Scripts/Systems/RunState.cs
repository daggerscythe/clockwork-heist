// what the player takes from one floor to the next during one run of the game
public static class RunState
{
    private static readonly int[] upgrades = new int[System.Enum.GetValues(typeof(Upgrade)).Length]; // tiers of each shop upgrade in upgrade order
    private static readonly bool[] taught = new bool[System.Enum.GetValues(typeof(Ability)).Length]; // gadgets whose tutorial card showed this run in Ability order

    public static bool HasCarry { get; private set; } // true once a floor was cleared this run
    public static int Coins { get; private set; } // coins carried to the next floor
    public static int[] Gadgets { get; private set; } // count of each gadget in Ability order
    public static int Tonics { get; private set; } // health tonics carried to the next floor

    // floor the shop leads to or empty when no shop is on the way
    public static string NextFloor { get; private set; } = "";

    // a copy of every upgrade tier for the save
    public static int[] Upgrades => (int[])upgrades.Clone();

    // a copy of which gadgets were explained for the save
    public static bool[] Taught => (bool[])taught.Clone();

    // how many tiers of an upgrade the player bought this run
    public static int UpgradeLevel(Upgrade upgrade)
    {
        return upgrades[(int)upgrade];
    }

    // one more tier of an upgrade from the shop
    public static void AddUpgrade(Upgrade upgrade)
    {
        upgrades[(int)upgrade]++;
    }

    // true once the tutorial card of a gadget showed this run
    public static bool WasTaught(Ability gadget)
    {
        return taught[(int)gadget];
    }

    // the tutorial card of a gadget just showed so later pickups of it stay quiet
    public static void Teach(Ability gadget)
    {
        taught[(int)gadget] = true;
    }

    // the exit into the shop says which floor comes after it
    public static void SetNextFloor(string floor)
    {
        NextFloor = floor;
    }

    // keeps the coins gadget counts and tonics for the next floor
    public static void Keep(int coins, int[] gadgets, int tonics)
    {
        HasCarry = true;
        Coins = coins;
        Gadgets = (int[])gadgets.Clone();
        Tonics = tonics;
    }

    // a continued game starts with the upgrades the next floor and the explained gadgets from the save and carries nothing
    public static void Resume(int[] savedUpgrades, string nextFloor, bool[] savedTaught)
    {
        Clear();
        NextFloor = nextFloor ?? "";
        for (int i = 0; i < upgrades.Length && i < savedUpgrades.Length; i++) upgrades[i] = savedUpgrades[i];
        for (int i = 0; i < taught.Length && i < savedTaught.Length; i++) taught[i] = savedTaught[i];
    }

    // a new game starts with nothing carried no upgrades and nothing explained
    public static void Clear()
    {
        HasCarry = false;
        Coins = 0;
        Gadgets = null;
        Tonics = 0;
        NextFloor = "";
        System.Array.Clear(upgrades, 0, upgrades.Length);
        System.Array.Clear(taught, 0, taught.Length);
    }
}