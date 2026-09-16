using System.Reflection;
using EFT;
using HarmonyLib;
using QuickSell.Components;
using SPT.Reflection.Patching;
using SPT.Reflection.Utils;
using UnityEngine;

namespace QuickSell.Patches;

public class OnGameStartedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnGameStarted));
    }

    [PatchPostfix]
    public static void PatchPostfix(GameWorld __instance)
    {
        if (ClientAppUtils.GetMainApp().TryGetComponent<QuickSellComponent>(out var component))
        {
            Object.Destroy(component);
        }
    }
}
