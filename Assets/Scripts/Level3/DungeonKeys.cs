// ============================================================
// Title:       DungeonKeys
// Version:     1.0
// Written by:  cthullu96
// Description: the keys the player is carrying in the level 3
//              dungeon. DungeonKey adds one when it's picked up,
//              KeySlot takes one when it's placed in a door.
//              cleared when the level loads (Level3Manager).
// ============================================================

public static class DungeonKeys
{
    public static int Held { get; private set; }    //carrying right now
    public static int Found { get; private set; }   //picked up this run, placed or not

    public static void Reset()
    {
        Held = 0;
        Found = 0;
    }

    public static void Add()
    {
        Held++;
        Found++;
    }

    //takes one key if there is one
    public static bool Take()
    {
        if (Held <= 0)
            return false;
        Held--;
        return true;
    }
}
