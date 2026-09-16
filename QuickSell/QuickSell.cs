using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using QuickSell.Components;
using QuickSell.Utils;
using SPT.Reflection.Patching;
using UnityEngine;

#pragma warning disable CA2211

namespace QuickSell;

// Original author: Tadikas
[BepInPlugin("com.ozen.quicksell", "Quick Sell (Custom)", "2.0.0")]
[BepInDependency("Tyfon.UIFixes", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.swiftxp.spt.showmethemoney", BepInDependency.DependencyFlags.SoftDependency)]
public class QuickSell : BaseUnityPlugin
{
    public static ManualLogSource LogSource;

    public static ConfigEntry<float> PriceModifier;
    public static ConfigEntry<bool> IgnoreFleaCapacity;
    public static ConfigEntry<FleaOffer> FleaOfferValue;
    public static ConfigEntry<KeyboardShortcut> KeybindTraders;
    public static ConfigEntry<KeyboardShortcut> KeybindFlea;

    private static ConfigEntry<string> _tradersToIgnore;
    private static ConfigEntry<bool> _enableKeybinds;

    public static readonly List<string> IgnoredTraders = [];

    private void Awake()
    {
        LogSource = Logger;

        var patchManager = new PatchManager(this, true);
        patchManager.EnablePatches();

        PriceModifier = Config.Bind(
            "General",
            "Sell Price Modifier",
            1f,
            new ConfigDescription(
                "Modifier applied to the base average price",
                new AcceptableValueRange<float>(0.5f, 1.5f),
                new ConfigurationManagerAttributes { Order = 7, ShowRangeAsPercent = false }
            )
        );
        IgnoreFleaCapacity = Config.Bind(
            "General",
            "Ignore Flea Limit",
            false,
            new ConfigDescription(
                "Allows to quick sell items on the flea even beyond the limit",
                null,
                new ConfigurationManagerAttributes { Order = 6 }
            )
        );
        FleaOfferValue = Config.Bind(
            "General",
            "Flea Offer Value",
            FleaOffer.Min,
            new ConfigDescription(
                "Price at which an item is sold, at minimum or average",
                null,
                new ConfigurationManagerAttributes { Order = 5 }
            )
        );
        _tradersToIgnore = Config.Bind(
            "General",
            "Trader(s) to ignore",
            string.Empty,
            new ConfigDescription(
                "List of traders to be ignored, separated by commas. You can enter either the trader's ID or their name\nExample: Prapor,Skier,Peacekeeper",
                null,
                new ConfigurationManagerAttributes { Order = 4 }
            )
        );
        _enableKeybinds = Config.Bind(
            "General",
            "Keybinds",
            true,
            new ConfigDescription("Allows using keybinds to sell", null, new ConfigurationManagerAttributes { Order = 3 })
        );
        KeybindTraders = Config.Bind(
            "General",
            "Trader Keybind",
            new KeyboardShortcut(KeyCode.M),
            new ConfigDescription("Sell to traders keybind", null, new ConfigurationManagerAttributes { Order = 2 })
        );
        KeybindFlea = Config.Bind(
            "General",
            "Flea Keybind",
            new KeyboardShortcut(KeyCode.N),
            new ConfigDescription("Sell to flea keybind", null, new ConfigurationManagerAttributes { Order = 1 })
        );

        _tradersToIgnore.SettingChanged += OnTradersToIgnoreChanged;
        _enableKeybinds.SettingChanged += OnKeybindsConfigChanged;

        OnTradersToIgnoreChanged(null, null);
        OnKeybindsConfigChanged(null, null);
    }

    private void OnKeybindsConfigChanged(object sender, EventArgs e)
    {
        switch (_enableKeybinds.Value)
        {
            case true:
                gameObject.GetOrAddComponent<QuickSellComponent>();
                break;
            case false:
            {
                if (gameObject.TryGetComponent<QuickSellComponent>(out var component))
                {
                    Destroy(component);
                }
                break;
            }
        }
    }

    private static void OnTradersToIgnoreChanged(object sender, EventArgs e)
    {
        IgnoredTraders.Clear();
        var tradersToIg = _tradersToIgnore
            .Value.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0);

        foreach (var trader in tradersToIg)
        {
            IgnoredTraders.Add(trader);
        }
    }

    public enum FleaOffer
    {
        Min,
        Ave,
    }
}
