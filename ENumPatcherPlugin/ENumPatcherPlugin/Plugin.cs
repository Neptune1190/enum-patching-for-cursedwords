using System;
using System.Linq;
using BepInEx;

[BepInPlugin("Orpheus1190.enumverifier", "Enum Verifier", "1.0.0")]
public class EnumVerifierPlugin : BaseUnityPlugin
{
    private void Awake()
    {
        Logger.LogInfo("Enum verifier loaded.");

        string[] names = Enum.GetNames(typeof(TileType));

        Logger.LogInfo(string.Join(", ", names));
        Logger.LogInfo("Has Yellow: " + names.Contains("Yellow"));
        Logger.LogInfo("(TileType)12 = " + ((TileType)12));
    }
}