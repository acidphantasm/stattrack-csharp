// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Local
namespace StattrackClient.Patches;

using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

internal class WeaponInspectionPreviewPatch : ModulePatch
{
    private static readonly Dictionary<int, InspectionHeight> OriginalPreviewHeights = new();

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.Show));
    }

    [PatchPrefix]
    private static void PatchPrefix(ItemSpecificationPanel __instance)
    {
        Restore(__instance);
    }

    [PatchPostfix]
    private static void PatchPostfix(ItemSpecificationPanel __instance)
    {
        if (!Plugin.CompactWeaponPreview.Value || __instance._item is not Weapon || __instance._cameraImage == null)
        {
            return;
        }

        var cameraRect = __instance._cameraImage.GetComponent<RectTransform>();
        if (cameraRect == null)
        {
            return;
        }

        var previewRect = FindPreviewRectToResize(cameraRect, __instance);
        if (previewRect == null)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();
        if (previewRect.rect.height <= 0f)
        {
            return;
        }

        var originalHeight = new InspectionHeight(previewRect);
        OriginalPreviewHeights[__instance.GetInstanceID()] = originalHeight;
        originalHeight.Compact();
    }

    private static RectTransform FindPreviewRectToResize(RectTransform cameraRect, ItemSpecificationPanel inspectionPanel)
    {
        Transform previewSection = cameraRect;
        var attachmentGrid = inspectionPanel._modsContainer;
        while (previewSection.parent != null)
        {
            var containsAttachments = attachmentGrid != null && attachmentGrid.IsChildOf(previewSection);
            if (previewSection == inspectionPanel.transform || containsAttachments)
            {
                break;
            }

            var parent = previewSection.parent;
            if (parent.GetComponent<VerticalLayoutGroup>() != null)
            {
                return previewSection.TryCast<RectTransform>();
            }

            previewSection = parent;
        }

        return cameraRect;
    }

    internal static void Restore(ItemSpecificationPanel instance)
    {
        if (OriginalPreviewHeights.Remove(instance.GetInstanceID(), out var originalHeight))
        {
            originalHeight.Restore();
        }
    }
}

internal class InspectionHeight
{
    private const float CompactHeightScale = 0.9f;

    private readonly RectTransform _rect;
    private readonly Vector2 _originalSizeDelta;
    private readonly float _originalHeight;
    private readonly LayoutElement _layout;
    private readonly float _minHeight;
    private readonly float _preferredHeight;
    private readonly float _flexibleHeight;
    private readonly bool _addedLayout;

    internal RectTransform Rect
    {
        get => _rect;
    }

    internal InspectionHeight(RectTransform rect)
    {
        _rect = rect;
        _originalSizeDelta = rect.sizeDelta;
        _originalHeight = rect.rect.height;
        
        var parentLayout = rect.parent?.GetComponent<VerticalLayoutGroup>();
        if (parentLayout == null || !parentLayout.childControlHeight)
        {
            return;
        }
        
        _layout = rect.GetComponent<LayoutElement>();
        if (_layout == null || !_layout.enabled)
        {
            _layout = rect.gameObject.AddComponent<LayoutElement>();
            _addedLayout = true;
        }

        _minHeight = _layout.minHeight;
        _preferredHeight = _layout.preferredHeight;
        _flexibleHeight = _layout.flexibleHeight;
    }

    internal void Compact()
    {
        var height = _originalHeight * CompactHeightScale;
        if (_layout != null)
        {
            _layout.minHeight = height;
            _layout.preferredHeight = height;
            _layout.flexibleHeight = 0f;
        }
        else
        {
            _rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        LayoutRebuilder.MarkLayoutForRebuild(_rect);
    }

    internal void Restore()
    {
        if (_rect == null)
        {
            return;
        }

        if (_layout != null)
        {
            _layout.minHeight = _minHeight;
            _layout.preferredHeight = _preferredHeight;
            _layout.flexibleHeight = _flexibleHeight;
            if (_addedLayout)
            {
                _layout.enabled = false;
                Object.Destroy(_layout);
            }

            // this is very specifically for the handbook cause the handbook is fucking cursed and nobody uses it but eventually one person will complain that it is broken
            _rect.sizeDelta = new Vector2(_rect.sizeDelta.x, _originalSizeDelta.y);
        }
        else
        {
            _rect.sizeDelta = _originalSizeDelta;
        }

        LayoutRebuilder.MarkLayoutForRebuild(_rect);
    }
}

internal class WeaponInspectionStatBarsPatch : ModulePatch
{
    private static readonly Dictionary<int, List<InspectionHeight>> OriginalBarHeights = new();

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.RecreateAttributeBars));
    }

    [PatchPostfix]
    private static void PatchPostfix(ItemSpecificationPanel __instance)
    {
        if (!Plugin.CompactWeaponStatBars.Value || __instance._item is not Weapon)
        {
            Restore(__instance);
            return;
        }

        var instanceId = __instance.GetInstanceID();
        if (!OriginalBarHeights.TryGetValue(instanceId, out var originalHeights))
        {
            Canvas.ForceUpdateCanvases();
            originalHeights = new List<InspectionHeight>();
            OriginalBarHeights[instanceId] = originalHeights;
        }

        originalHeights.RemoveAll(originalHeight => originalHeight.Rect == null);
        
        var statBarContainer = __instance._charPanelContainer;
        var durabilityBar = __instance._charDurability;
        var masteringBar = __instance._charMastering;
        if (statBarContainer != null)
        {
            for (var i = 0; i < statBarContainer.childCount; i++)
            {
                var bar = statBarContainer.GetChild(i).GetComponent<CharacteristicPanel>();
                if (bar != durabilityBar && bar != masteringBar)
                {
                    CompactBar(bar, originalHeights);
                }
            }
        }

        CompactBar(durabilityBar, originalHeights);
        CompactBar(masteringBar, originalHeights);
    }

    private static void CompactBar(CharacteristicPanel bar, List<InspectionHeight> originalHeights)
    {
        if (bar == null)
        {
            return;
        }

        var rect = bar.GetComponent<RectTransform>();
        if (rect == null || rect.rect.height <= 0f)
        {
            return;
        }

        var originalHeight = originalHeights.Find(height => height.Rect == rect);
        if (originalHeight == null)
        {
            originalHeight = new InspectionHeight(rect);
            originalHeights.Add(originalHeight);
        }

        originalHeight.Compact();
    }

    internal static void Restore(ItemSpecificationPanel instance)
    {
        if (!OriginalBarHeights.Remove(instance.GetInstanceID(), out var originalHeights))
        {
            return;
        }

        foreach (var originalHeight in originalHeights)
        {
            originalHeight.Restore();
        }
    }
}

internal class WeaponInspectionSlotsPatch : ModulePatch
{
    private const float SlotScale = 0.85f;
    private static readonly Dictionary<int, (GridLayoutGroup Grid, Vector2 CellSize, GridLayoutGroup.Constraint Constraint, List<(Transform Slot, Vector3 Scale)> SlotScales)> OriginalAttachmentLayouts = new();

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.CreateModSlots));
    }

    [PatchPrefix]
    private static void PatchPrefix(ItemSpecificationPanel __instance)
    {
        Restore(__instance);
    }

    [PatchPostfix]
    private static void PatchPostfix(ItemSpecificationPanel __instance, CompoundItem compoundItem)
    {
        if (!Plugin.CompactWeaponAttachmentSlots.Value || compoundItem is not Weapon || __instance._modsContainer == null)
        {
            return;
        }

        var attachmentContainer = __instance._modsContainer;
        var grid = attachmentContainer.GetComponent<GridLayoutGroup>();
        if (grid == null || attachmentContainer.childCount == 0)
        {
            return;
        }

        var originalSlotScales = new List<(Transform Slot, Vector3 Scale)>();
        OriginalAttachmentLayouts[__instance.GetInstanceID()] = (grid, grid.cellSize, grid.constraint, originalSlotScales);
        grid.cellSize *= SlotScale;
        
        if (grid.startAxis == GridLayoutGroup.Axis.Horizontal)
        {
            grid.constraint = GridLayoutGroup.Constraint.Flexible;
        }

        for (var i = 0; i < attachmentContainer.childCount; i++)
        {
            var slot = attachmentContainer.GetChild(i);
            if (slot.GetComponent<ModSlotView>() != null)
            {
                originalSlotScales.Add((slot, slot.localScale));
                slot.localScale *= SlotScale;
            }
        }
    }

    internal static void Restore(ItemSpecificationPanel instance)
    {
        if (!OriginalAttachmentLayouts.Remove(instance.GetInstanceID(), out var originalLayout) || originalLayout.Grid == null)
        {
            return;
        }

        originalLayout.Grid.cellSize = originalLayout.CellSize;
        originalLayout.Grid.constraint = originalLayout.Constraint;
        foreach (var (slot, originalScale) in originalLayout.SlotScales)
        {
            if (slot != null)
            {
                slot.localScale = originalScale;
            }
        }
    }
}

internal class WeaponInspectionActionButtonsPatch : ModulePatch
{
    private const float ButtonHeightScale = 0.9f;
    private const float RowSpacingScale = 0.75f;

    private static readonly Dictionary<int, (GridLayoutGroup Grid, Vector2 CellSize, Vector2 Spacing)> OriginalButtonGrids = new();
    private static readonly Dictionary<int, (VerticalLayoutGroup Group, float Spacing)> OriginalButtonLists = new();

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.InitInteractionButtonsPanel));
    }

    [PatchPrefix]
    private static void PatchPrefix(ItemSpecificationPanel __instance)
    {
        Restore(__instance);
    }

    [PatchPostfix]
    private static void PatchPostfix(ItemSpecificationPanel __instance)
    {
        if (!Plugin.CompactWeaponActionButtons.Value || __instance._item is not Weapon)
        {
            return;
        }

        var buttonContainer = __instance._interactionButtonsContainer?._buttonsContainer;
        if (buttonContainer == null)
        {
            return;
        }

        var instanceId = __instance.GetInstanceID();
        var grid = buttonContainer.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            OriginalButtonGrids[instanceId] = (grid, grid.cellSize, grid.spacing);
            grid.cellSize = new Vector2(grid.cellSize.x, grid.cellSize.y * ButtonHeightScale);
            grid.spacing = new Vector2(grid.spacing.x, grid.spacing.y * RowSpacingScale);
        }
        else
        {
            var group = buttonContainer.GetComponent<VerticalLayoutGroup>();
            if (group != null)
            {
                OriginalButtonLists[instanceId] = (group, group.spacing);
                group.spacing *= RowSpacingScale;
            }
        }
    }

    internal static void Restore(ItemSpecificationPanel instance)
    {
        var instanceId = instance.GetInstanceID();
        if (OriginalButtonGrids.Remove(instanceId, out var grid) && grid.Grid != null)
        {
            grid.Grid.cellSize = grid.CellSize;
            grid.Grid.spacing = grid.Spacing;
        }

        if (OriginalButtonLists.Remove(instanceId, out var list) && list.Group != null)
        {
            list.Group.spacing = list.Spacing;
        }
    }
}

internal class WeaponInspectionClosePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.Close));
    }

    [PatchPrefix]
    private static void PatchPrefix(ItemSpecificationPanel __instance)
    {
        WeaponInspectionPreviewPatch.Restore(__instance);
        WeaponInspectionSlotsPatch.Restore(__instance);
        WeaponInspectionStatBarsPatch.Restore(__instance);
        WeaponInspectionActionButtonsPatch.Restore(__instance);
    }
}
