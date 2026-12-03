// what the player takes from one floor to the next during one run of the game
public static class RunState
{
    public static bool HasCarry { get; private set; } // true once a floor was cleared this run
    public static int Coins { get; private set; } // coins carried to the next floor
    public static int[] Gadgets { get; private set; } // count of each gadget in Ability order

    // keeps the coins and gadget counts for the next floor
    public static void Keep(int coins, int[] gadgets)
    {
        HasCarry = true;
        Coins = coins;
        Gadgets = (int[])gadgets.Clone();
    }

    // a new game starts with nothing carried
    public static void Clear()
    {
        HasCarry = false;
        Coins = 0;
        Gadgets = null;
    }
}