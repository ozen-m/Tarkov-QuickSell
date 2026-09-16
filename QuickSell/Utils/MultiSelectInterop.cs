using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BepInEx.Bootstrap;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;

namespace QuickSell.Utils;

/// <summary>
/// Provides access to UI Fixes' multiselect functionality.
/// </summary>
internal static class MultiSelect
{
    private static readonly Version _requiredVersion = new(2, 5);

    private static bool? _uiFixesLoaded;
    private static Func<int> _getCountMethod;
    private static Func<IEnumerable<Item>> _getItemsMethod;
    private static Func<Func<Item, Task>, ItemUiContext, Task> _applyMethod;

    /// <value><c>Count</c> represents the number of items in the current selection, null if UI Fixes is not present.</value>
    public static int Count => Loaded() ? _getCountMethod() : 0;

    /// <value><c>Items</c> is an enumerable list of items in the current selection, empty if UI Fixes is not present.</value>
    public static IEnumerable<Item> Items => !Loaded() ? [] : _getItemsMethod();

    /// <summary>
    /// This method takes an <c>Action</c> and calls it *sequentially* on each item in the current selection.
    /// Will no-op if UI Fixes is not present.
    /// </summary>
    /// <param name="action">The action to call on each item.</param>
    /// <param name="itemUiContext">Optional <c>ItemUiContext</c>; will use <c>ItemUiContext.Instance</c> if not provided.</param>
    public static void Apply(Action<Item> action, ItemUiContext itemUiContext = null)
    {
        if (!Loaded())
        {
            return;
        }

        _ = _applyMethod(FuncAsync, itemUiContext);
        return;

        Task FuncAsync(Item item)
        {
            action(item);
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// This method takes an <c>Func</c> that returns a <c>Task</c> and calls it *sequentially* on each item in the current selection.
    /// Will return a completed task immediately if UI Fixes is not present.
    /// </summary>
    /// <param name="func">The function to call on each item</param>
    /// <param name="itemUiContext">Optional <c>ItemUiContext</c>; will use <c>ItemUiContext.Instance</c> if not provided.</param>
    /// <returns>A <c>Task</c> that will complete when all the function calls are complete.</returns>
    public static Task ApplyAsync(Func<Item, Task> func, ItemUiContext itemUiContext = null)
    {
        return !Loaded() ? Task.CompletedTask : _applyMethod(func, itemUiContext);
    }

    private static bool Loaded()
    {
        if (_uiFixesLoaded.HasValue)
        {
            return _uiFixesLoaded.Value;
        }

        var present =
            Chainloader.PluginInfos.TryGetValue("com.tyfon.uifixes", out var pluginInfo)
            || Chainloader.PluginInfos.TryGetValue("Tyfon.UIFixes", out pluginInfo); // TODO: Remove in 4.1.x
        var correctVersion = present && pluginInfo.Metadata.Version >= _requiredVersion;
        _uiFixesLoaded = present && correctVersion;

        if (_uiFixesLoaded.Value)
        {
            var multiSelectType = Type.GetType("UIFixes.MultiSelect, Tyfon.UIFixes");
            var multiSelectControllerType = Type.GetType("UIFixes.MultiSelectController, Tyfon.UIFixes");
            if (multiSelectType is not null && multiSelectControllerType is not null)
            {
                var getCountMethodInfo = AccessTools.Method(multiSelectControllerType, "GetCount");
                _getCountMethod = AccessTools.MethodDelegate<Func<int>>(getCountMethodInfo);
                var getItemsMethodInfo = AccessTools.Method(multiSelectControllerType, "GetItems");
                _getItemsMethod = AccessTools.MethodDelegate<Func<IEnumerable<Item>>>(getItemsMethodInfo);
                var applyMethodInfo = AccessTools.Method(multiSelectControllerType, "Apply");
                _applyMethod = AccessTools.MethodDelegate<Func<Func<Item, Task>, ItemUiContext, Task>>(applyMethodInfo);
                QuickSell.LogSource.LogInfo("UI Fixes interop loaded successfully");
            }
            else
            {
                QuickSell.LogSource.LogError($"UI Fixes {pluginInfo!.Metadata.Version} is present but something went wrong");
                _uiFixesLoaded = false;
            }
        }

        if (present && !correctVersion)
        {
            QuickSell.LogSource.LogWarning(
                $"UI Fixes {pluginInfo.Metadata.Version} is present but {_requiredVersion} is required, interop will not work"
            );
        }

        return _uiFixesLoaded.Value;
    }
}
