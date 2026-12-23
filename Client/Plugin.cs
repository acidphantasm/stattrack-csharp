using StattrackClient.Patches;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

namespace StattrackClient
{
    [BepInPlugin("com.acidphantasm.stattrack", "acidphantasm-StatTrack", "3.0.0")]
    [BepInDependency("com.sptushonka.core")]
    public class Plugin : BasePlugin
    {
        public static ManualLogSource LogSource;

        public override void Load()
        {
            LogSource = Log;

            new WeaponPatch().Enable();
            new WeaponOnShotPatch().Enable();
            new PlayerPatch().Enable();
            new PlayerPatch2().Enable();
            new GameWorldPatch().Enable();
            new MenuLoadPatch().Enable();
            new InsurancePatch().Enable();
        }
    }
}
