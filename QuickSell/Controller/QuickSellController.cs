using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.Trading;
using EFT.UI;
using EFT.UI.Ragfair;
using HarmonyLib;
using QuickSell.Utils;
using SPT.Reflection.Utils;

namespace QuickSell.Controller;

public static class QuickSellController
{
    private static readonly MongoID _roubleTpl = new("5449016a4bdc2d6f028b456f");
    private static readonly MongoID _dollarTpl = new("5696686a4bdc2da3298b456a");
    private static readonly MongoID _euroTpl = new("569668774bdc2da2298b4568");

    private static TarkovApplication TarkovApplication => ClientAppUtils.GetMainApp();
    private static MainMenuControllerClass MainMenu => _mainMenuControllerClassField(TarkovApplication);
    private static ISession Session => TarkovApplication.GetClientBackEndSession();

    public static void UIFixesHandler(Action<Item> callback, Item item)
    {
        if (MultiSelect.Count <= 1)
        {
            callback(item);
            return;
        }

        if (!MultiSelect.Items.Contains(item))
        {
            callback(item);
            return;
        }

        MultiSelect.Apply(callback);
    }

    public static void SellTrader(Item item)
    {
        var bestTrader = SelectTrader(item, out var userItemPrice);
        if (bestTrader is null)
        {
            CommonUtils.SendError("Item cannot be sold traders");
            return;
        }

        var price = userItemPrice!.Value.Amount;

        ITraderInteractions interactions = bestTrader.ITraderInteractions;
        interactions.ConfirmSell(bestTrader.Id, [new TradingItemReference { Item = item, Count = item.StackObjectsCount }], price, PlaySellSound);

        CommonUtils.SendNotification($"Sold: {userItemPrice!.Value.Amount} to {bestTrader.LocalizedName}");
    }

    public static void SellFlea(Item item)
    {
        if (Singleton<MenuUI>.Instance.TradingScreen == null)
        {
            CommonUtils.SendError("Could not load tradingScreen");
            return;
        }

        var inventoryControllerClass = MainMenu.InventoryController;
        if (inventoryControllerClass == null)
        {
            CommonUtils.SendError("Could not load inventoryControllerClass");
            return;
        }

        var ragFairClass = Session.RagFair;
        if (!ragFairClass.Available)
        {
            CommonUtils.SendError("Flea market is not available");
            return;
        }

        var lootItemClass = new CompoundItem[] { inventoryControllerClass.Inventory.Stash };
        var helper = new RagfairOfferSellHelperClass(lootItemClass[0].Grids[0], inventoryControllerClass);
        if (!helper.HighlightedAtRagfair(item))
        {
            CommonUtils.SendError("Item cannot be sold on the flea");
            return;
        }

        var maxOffers = ragFairClass.GetMaxOffersCount(ragFairClass.MyRating);
        var currentOffers = ragFairClass.MyOffersCount;

        if (!QuickSell.IgnoreFleaCapacity.Value && currentOffers >= maxOffers)
        {
            CommonUtils.SendError("You have reached the maximum number of offers");
            return;
        }
        ragFairClass.GetMarketPrices(item.StringTemplateId, (prices) => OnReceivePrice(item, prices));
    }

    private static void OnReceivePrice(Item item, ItemMarketPrices prices)
    {
        var itemSoldFor = QuickSell.FleaOfferValue.Value switch
        {
            QuickSell.FleaOffer.Min => Math.Ceiling(prices.min),
            QuickSell.FleaOffer.Ave => Math.Ceiling(prices.avg * QuickSell.PriceModifier.Value),
            _ => throw new InvalidEnumArgumentException($"{QuickSell.FleaOfferValue.Value.ToString()} is invalid!")
        };

        GClass2335[] requirements =
        [
            new() { _tpl = GClass3130.GetCurrencyId(ECurrencyType.RUB), count = itemSoldFor, onlyFunctional = true },
        ];

        if (Session is null)
        {
            CommonUtils.SendNotification($"Session is not available");
            return;
        }
        Session.RagfairAddOffer(false, [item.Id], requirements, PlaySellSound);

        var count = item.StackObjectsCount;
        if (count > 1)
        {
            var totalProfit = itemSoldFor * count;
            CommonUtils.SendNotification($"Total Posted: {totalProfit} - {itemSoldFor} x {count}");
        }
        else
        {
            CommonUtils.SendNotification($"Posted: {itemSoldFor}");
        }
    }

    // Returns Trader with best offer of null if unsellable
    private static TraderClass SelectTrader(Item item, out TraderClass.GStruct300? bestOffer)
    {
        bestOffer = null;
        int bestPrice = int.MinValue;
        TraderClass bestTrader = null;

        foreach (var trader in (List<TraderClass>)Session.Traders)
        {
            if (!IsTraderAvailable(trader)) continue;

            var offer = trader.GetUserItemPrice(item);

            if (offer == null) continue;

            var price = NormalizeOffer(offer);
            if (bestPrice >= price) continue;

            bestOffer = offer;
            bestPrice = price;
            bestTrader = trader;
        }
        return bestTrader;
    }

    private static int NormalizeOffer(TraderClass.GStruct300? offer)
    {
        MongoID offerCurrencyId = offer!.Value.CurrencyId!.Value;
        if (offerCurrencyId == _dollarTpl)
        {
            return ConversionUtils.ConvertFromUsd(offer.Value.Amount);
        }
        if (offerCurrencyId == _euroTpl)
        {
            return ConversionUtils.ConvertFromEur(offer.Value.Amount);
        }
        return offer.Value.Amount;
    }

    private static bool IsTraderAvailable(TraderClass trader)
    {
        bool isAvailable = trader.Info.Available &&
                           !trader.Info.Disabled &&
                           trader.Info.Unlocked &&
                           !trader.Settings.AvailableInRaid;
        if (!isAvailable) return false;

        foreach (var ignoredTrader in QuickSell.IgnoredTraders)
        {
            if (ignoredTrader.Equals(trader.Id, StringComparison.OrdinalIgnoreCase) ||
                ignoredTrader.Equals(trader.LocalizedName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }
        return true;
    }

    private static void PlaySellSound(IResult result)
    {
        if (result.Succeed) Singleton<GUISounds>.Instance.PlayUISound(EUISoundType.TradeOperationComplete);
    }

    private static readonly AccessTools.FieldRef<TarkovApplication, MainMenuControllerClass> _mainMenuControllerClassField =
        AccessTools.FieldRefAccess<TarkovApplication, MainMenuControllerClass>("mainMenuControllerClass");
}
