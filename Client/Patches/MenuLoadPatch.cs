namespace StattrackClient.Patches;

using System.Reflection;
using Il2CppSystem.Threading.Tasks;
using SPTushonka.Reflection.Il2Cpp;
using Comfort.Common;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using Utils;

public class MenuLoadPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(EftClientBackendSession), nameof(EftClientBackendSession.RequestBuilds));
    }

    [PatchPostfix]
    public static async void Postfix(Task<IResult> __result)
    {
        await __result.AsManaged();
        await JsonFileUtils.LoadFromServer();
    }
}
