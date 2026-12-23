namespace StattrackClient.Patches;

using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;

internal class FleaMarketRestrictionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.TryGetRagfairAttribute));
    }

    [PatchPostfix]
    private static void PatchPostfix(ref bool __result, ref ItemAttribute attribute)
    {
        if (!Plugin.HideFleaMarketRestrictionAttribute.Value || !__result || attribute == null)
        {
            return;
        }

        var restriction = "ragfair/NotForSell".Localized();
        if (!string.Equals(attribute.DisplayName, restriction, StringComparison.OrdinalIgnoreCase) && !string.Equals(attribute.StringValue?.Invoke(), restriction, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        attribute = null;
        __result = false;
    }
}
