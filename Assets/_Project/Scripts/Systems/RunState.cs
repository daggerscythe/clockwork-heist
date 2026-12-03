// what the player takes from one floor to the next during one run of the game
public static class RunState
{
    private static readonly int[] upgrades = new int[System.Enum.GetValues(typeof(Upgrade)).Length]; // tiers of each shop upgrade in upgrade order
    
    public static bool HasCarry { get; private set; } // true once a floor was cleared this run
    public static int Coins { get; private set; } // coins carried to the next floor
    public static int[] Gadgets { get; private set; } // count of each gadget in Ability order

    // floor the shop leads to or empty when no shop is on the way
    public static string NextFloor { get; private set; } = "";

    // a copy of every upgrade tier for the save
    public static int[] Upgrades => (int[])upgrades.Clone();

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

    // the exit into the shop says which floor comes after it
    public static void SetNextFloor(string floor)
    {
        NextFloor = floor;
    }

    // keeps the coins and gadget counts for the next floor
    public static void Keep(int coins, int[] gadgets)
    {
        HasCarry = true;
        Coins = coins;
        Gadgets = (int[])gadgets.Clone();
    }

    // a continued game starts with the upgrades and the next floor from the save and carries nothing
    public static void Resume(int[] savedUpgrades, string nextFloor)
    {
        Clear();
        NextFloor = nextFloor ?? "";
        for (int i = 0; i < upgrades.Length && i < savedUpgrades.Length; i++) upgrades[i] = savedUpgrades[i];
    }

    // a new game starts with nothing carried and no upgrades
    public static void Clear()
    {
        HasCarry = false;
        Coins = 0;
        Gadgets = null;
        NextFloor = "";
        System.Array.Clear(upgrades, 0, upgrades.Length);
    }
}