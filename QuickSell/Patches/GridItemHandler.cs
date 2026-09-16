using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using SPT.Reflection.Patching;

namespace QuickSell.Patches;

public static class GridItemHandler
{
    public static Item HoveredItem { get; set; }

    public class GridItemOnPointerExitPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(GridItemView).GetMethod(nameof(GridItemView.OnPointerExit));
        }

        [PatchPostfix]
        public static void Postfix(GridItemView __instance)
        {
            HoveredItem = null;
        }
    }

    public class GridItemOnPointerEnterPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return typeof(GridItemView).GetMethod(nameof(GridItemView.OnPointerEnter));
        }

        [PatchPostfix]
        public static void Postfix(GridItemView __instance)
        {
            HoveredItem = __instance.Item;
        }
    }
}
