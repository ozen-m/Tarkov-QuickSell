using System.Reflection;
using EFT;
using HarmonyLib;
using QuickSell.Components;
using SPT.Reflection.Patching;

namespace QuickSell.Patches;

public class ComponentEntryPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(TarkovApplication), nameof(TarkovApplication.OnApplicationLoaded));
    }

    [PatchPostfix]
    public static void PatchPostfix(TarkovApplication __instance)
    {
        if (QuickSell.EnableKeybinds.Value)
        {
            __instance.GetOrAddComponent<QuickSellComponent>();
        }
    }
}
