using System;
using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;

namespace QuickSell.Utils;

public static class ShowMeTheMoneyInterop
{
    private static bool? _init;

    private static Func<Dictionary<MongoID, double>> _fleaPrices;
    private static Func<Item, double> _itemQualityModifier;

    private static bool Init()
    {
        if (_init.HasValue)
        {
            return _init.Value;
        }

        _init = false;
        var fleaPriceServiceType = AccessTools.TypeByName("ShowMeTheMoney.Services.FleaPricesService");
        if (fleaPriceServiceType is null)
        {
            return _init.Value;
        }

        var fleaPriceServiceInstanceGetter = AccessTools.PropertyGetter(fleaPriceServiceType, "Instance");
        if (fleaPriceServiceInstanceGetter is null)
        {
            return _init.Value;
        }

        var fleaPriceService = fleaPriceServiceInstanceGetter.Invoke(null, null);
        if (fleaPriceService is null)
        {
            return _init.Value;
        }

        var fleaPricesMethod = AccessTools.PropertyGetter(fleaPriceService.GetType(), "FleaPrices");
        _fleaPrices = AccessTools.MethodDelegate<Func<Dictionary<MongoID, double>>>(fleaPricesMethod, fleaPriceService);
        if (_fleaPrices is null)
        {
            return _init.Value;
        }

        var itemQualityModifierMethod = AccessTools.Method("ShowMeTheMoney.Services.ItemQualityService:GetItemQualityModifier");
        _itemQualityModifier = AccessTools.MethodDelegate<Func<Item, double>>(itemQualityModifierMethod);
        if (_itemQualityModifier is null)
        {
            return _init.Value;
        }

        _init = true;
        return _init.Value;
    }

    public static double GetItemPrice(MongoID itemTemplate)
    {
        return !Init() ? 0d : _fleaPrices().GetValueOrDefault(itemTemplate, 0d);
    }

    public static double GetItemQualityModifier(Item item)
    {
        return !Init() ? 0d : _itemQualityModifier(item);
    }
}
