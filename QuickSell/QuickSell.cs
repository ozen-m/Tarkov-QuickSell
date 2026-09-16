using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using QuickSell.Components;
using QuickSell.Utils;
using SPT.Reflection.Patching;
using SPT.Reflection.Utils;
using UnityEngine;

namespace QuickSell;

[BepInPlugin("com.ozen.quicksell", "Quick Sell", "2.1.0")]
[BepInDependency("com.tyfon.uifixes", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.swiftxp.spt.showmethemoney", BepInDependency.DependencyFlags.SoftDependency)]
public class QuickSell : BaseUnityPlugin
{
    public static ConfigEntry<float> PriceModifier { get; private set; }
    public static ConfigEntry<bool> IgnoreFleaCapacity { get; private set; }
    public static ConfigEntry<FleaOffer> FleaOfferValue { get; private set; }
    public static ConfigEntry<KeyboardShortcut> KeybindTraders { get; private set; }
    public static ConfigEntry<KeyboardShortcut> KeybindFlea { get; private set; }
    public static ConfigEntry<bool> EnableKeybinds { get; private set; }

    public static readonly List<string> IgnoredTraders = [];
    private static ConfigEntry<string> _tradersToIgnore;

    private void Awake()
    {
        L.SetLogger(Logger);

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
        EnableKeybinds = Config.Bind(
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
        EnableKeybinds.SettingChanged += OnKeybindsConfigChanged;

        OnTradersToIgnoreChanged(null, null);
    }

    private static void OnKeybindsConfigChanged(object sender, EventArgs e)
    {
        switch (EnableKeybinds.Value)
        {
            case true:
                ClientAppUtils.GetMainApp().GetOrAddComponent<QuickSellComponent>();
                break;
            case false:
            {
                if (ClientAppUtils.GetMainApp().TryGetComponent<QuickSellComponent>(out var component))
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
