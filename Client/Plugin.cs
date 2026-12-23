using StattrackClient.Patches;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

namespace StattrackClient
{
    [BepInPlugin("com.acidphantasm.stattrack", "acidphantasm-StatTrack", "3.0.0")]
    [BepInDependency("com.sptushonka.core")]
    public class Plugin : BasePlugin
    {
        public static ManualLogSource LogSource;
        internal static ConfigEntry<bool> HideFleaMarketRestrictionAttribute;
        internal static ConfigEntry<bool> CompactWeaponPreview;
        internal static ConfigEntry<bool> CompactWeaponAttachmentSlots;
        internal static ConfigEntry<bool> CompactWeaponStatBars;
        internal static ConfigEntry<bool> CompactWeaponActionButtons;

        public override void Load()
        {
            LogSource = Log;
            HideFleaMarketRestrictionAttribute = Config.Bind("Display", "Hide Flea Market Restriction Attribute", false,
                "Hide the Cannot be listed on Flea Market attribute in item inspection windows.");
            CompactWeaponPreview = Config.Bind("Display", "Compact Weapon Preview", true,
                "Reduce the weapon inspection preview height by 10%.");
            CompactWeaponAttachmentSlots = Config.Bind("Display", "Compact Weapon Attachment Slots", true,
                "Reduce the weapon inspection attachment slots width and height by 15%.");
            CompactWeaponStatBars = Config.Bind("Display", "Compact Weapon Stat Bars", true,
                "Reduce the weapon inspection height of horizontal stat bars by 10%.");
            CompactWeaponActionButtons = Config.Bind("Display", "Compact Weapon Action Buttons", true,
                "Reduce the weapon inspection vertical action button spacing by 25%. Also reduce the vertical action button size by 10%.");

            new WeaponPatch().Enable();
            new WeaponOnShotPatch().Enable();
            new PlayerPatch().Enable();
            new PlayerPatch2().Enable();
            new GameWorldPatch().Enable();
            new MenuLoadPatch().Enable();
            new InsurancePatch().Enable();
            
            // Display settings patching
            new FleaMarketRestrictionPatch().Enable();
            new WeaponInspectionPreviewPatch().Enable();
            new WeaponInspectionSlotsPatch().Enable();
            new WeaponInspectionStatBarsPatch().Enable();
            new WeaponInspectionActionButtonsPatch().Enable();
            new WeaponInspectionClosePatch().Enable();
        }
    }
}
