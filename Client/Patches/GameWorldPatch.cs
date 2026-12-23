using StattrackClient.Utils;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System.Reflection;

namespace StattrackClient.Patches
{
    internal class GameWorldPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.UnregisterPlayer));
        }

        [PatchPostfix]
        private static void PatchPostfix(IPlayer iPlayer)
        {
            if (iPlayer.IsYourPlayer) 
                JsonFileUtils.EndRaidMergeData();
        }
    }
}
