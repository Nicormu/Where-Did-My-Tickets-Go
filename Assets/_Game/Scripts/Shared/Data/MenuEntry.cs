// Lets a machine scene tell the Menu which machine to open on.
public static class MenuEntry
{
    private static string machineId;

    public static bool Pending => machineId != null;

    public static void ReturnTo(string id)
    {
        machineId = id;
    }

    // Reads it once, so a later visit to the Menu starts normally.
    public static string Consume()
    {
        string id = machineId;
        machineId = null;
        return id;
    }
}