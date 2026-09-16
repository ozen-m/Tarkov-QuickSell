using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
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
    private static MainMenuShowOperation MainMenu => _menuOperationField(TarkovApplication);
    private static IEftSession Session => TarkovApplication.GetClientBackEndSession();

    public static Task UIFixesHandlerAsync(Func<Item, Task> callback, Item item)
    {
        if (MultiSelect.Count <= 1 || !MultiSelect.Items.Contains(item))
        {
            return callback(item);
        }

        return MultiSelect.ApplyAsync(callback);
    }

    private static readonly TradingItemReference[] _tradingItemRefArray = [new()];

    public static async Task SellTraderAsync(Item item)
    {
        var bestTrader = SelectTrader(item, out var userItemPrice);
        if (bestTrader is null)
        {
            CommonUtils.SendError("Item cannot be sold traders");
            return;
        }

        var price = userItemPrice!.Value.Amount;
        var name = bestTrader.LocalizedName;
        _tradingItemRefArray[0] = new TradingItemReference { Item = item, Count = item.StackObjectsCount };

        var tcs = new TaskCompletionSource<IResult>();
        bestTrader._trading.ConfirmSell(bestTrader.Id, _tradingItemRefArray, price, tcs.SetResult);

        var sellResult = await tcs.Task;
        if (sellResult.Succeed)
        {
            PlaySellSound();
            CommonUtils.SendNotification($"Sold: {price:N0} to {name}");
        }
    }

    public static async Task SellFleaAsync(Item item)
    {
        if (Singleton<MenuUI>.Instance.TradingScreen == null)
        {
            CommonUtils.SendError("Could not load tradingScreen");
            return;
        }

        var inventoryController = MainMenu.InventoryController;
        if (inventoryController is null)
        {
            CommonUtils.SendError("Inventory controller is not available");
            return;
        }

        if (Session is null)
        {
            CommonUtils.SendNotification("Session is not available");
            return;
        }

        var ragFairClass = Session.RagFair;
        if (!ragFairClass.Available)
        {
            CommonUtils.SendError("Flea market is not available");
            return;
        }

        var lootItemClass = new CompoundItem[] { inventoryController.Inventory.Stash };
        var helper = new RagfairNewOfferContext(lootItemClass[0].Grids[0], inventoryController);
        if (!helper.HighlightedAtRagfair(item))
        {
            CommonUtils.SendError("Item cannot be sold on the flea");
            return;
        }

        if (
            !QuickSell.IgnoreFleaCapacity.Value
            && (
                ragFairClass.MyOffersCount /*currentOffers*/
                >= ragFairClass.GetMaxOffersCount(ragFairClass.MyRating) /*maxOffers*/
            )
        )
        {
            CommonUtils.SendError("You have reached the maximum number of offers");
            return;
        }

        int itemSoldFor;
        var cachedFleaPrice = ShowMeTheMoneyInterop.GetItemPrice(item.TemplateId);
        if (cachedFleaPrice > 0d)
        {
            cachedFleaPrice *= ShowMeTheMoneyInterop.GetItemQualityModifier(item);
            itemSoldFor = (int)cachedFleaPrice;
        }
        else
        {
            var tcs = new TaskCompletionSource<ItemMarketPrices>();
            ragFairClass.GetMarketPrices(item.StringTemplateId, tcs.SetResult);

            var prices = await tcs.Task;
            itemSoldFor = QuickSell.FleaOfferValue.Value switch
            {
                QuickSell.FleaOffer.Min => (int)(prices.min),
                QuickSell.FleaOffer.Ave => (int)(prices.avg * QuickSell.PriceModifier.Value),
                _ => throw new InvalidEnumArgumentException($"{QuickSell.FleaOfferValue.Value} is unrecognized!"),
            };
        }

        var postResult = await PostOnFleaAsync(item, itemSoldFor);
        if (postResult.Succeed)
        {
            PlaySellSound();
            var count = item.StackObjectsCount;
            if (count > 1)
            {
                var totalSale = itemSoldFor * count;
                CommonUtils.SendNotification($"Total Posted: {totalSale:N0} - {itemSoldFor:N0} x {count:N0}");
            }
            else
            {
                CommonUtils.SendNotification($"Posted: {itemSoldFor:N0}");
            }
        }
    }

    private static readonly string[] _itemIdsArray = [string.Empty];

    private static readonly BarterTemplate[] _requirementsArray = [new() { _tpl = _roubleTpl, onlyFunctional = true }];

    private static Task<IResult> PostOnFleaAsync(Item item, int itemSoldFor)
    {
        _itemIdsArray[0] = item.Id;
        _requirementsArray[0].count = itemSoldFor;
        var tcs = new TaskCompletionSource<IResult>();

        Session.RagfairAddOffer(false, _itemIdsArray, _requirementsArray, tcs.SetResult);
        return tcs.Task;
    }

    // Returns Trader with best offer or null if unsellable
    private static Trader SelectTrader(Item item, out Trader.ItemPrice? bestOffer)
    {
        bestOffer = null;
        var bestPrice = int.MinValue;
        Trader bestTrader = null;

        foreach (var trader in (List<Trader>)Session.Traders)
        {
            if (!IsTraderAvailable(trader))
            {
                continue;
            }

            var offer = trader.GetUserItemPrice(item);
            if (offer is null)
            {
                continue;
            }

            var price = NormalizeOffer(offer.Value);
            if (bestPrice >= price)
            {
                continue;
            }

            bestOffer = offer;
            bestPrice = price;
            bestTrader = trader;
        }
        return bestTrader;
    }

    private static int NormalizeOffer(Trader.ItemPrice offer)
    {
        var offerCurrencyId = offer.CurrencyId!.Value;
        if (offerCurrencyId == _dollarTpl)
        {
            return ConversionUtils.ConvertFromUsd(offer.Amount);
        }
        if (offerCurrencyId == _euroTpl)
        {
            return ConversionUtils.ConvertFromEur(offer.Amount);
        }
        return offer.Amount;
    }

    private static bool IsTraderAvailable(Trader trader)
    {
        var isAvailable = trader.Info.Available && !trader.Info.Disabled && trader.Info.Unlocked && !trader.Settings.AvailableInRaid;
        if (!isAvailable)
        {
            return false;
        }

        foreach (var ignoredTrader in QuickSell.IgnoredTraders)
        {
            if (
                ignoredTrader.Equals(trader.Id, StringComparison.OrdinalIgnoreCase)
                || ignoredTrader.Equals(trader.LocalizedName, StringComparison.OrdinalIgnoreCase)
            )
            {
                return false;
            }
        }
        return true;
    }

    private static void PlaySellSound()
    {
        Singleton<GUISounds>.Instance.PlayUISound(EUISoundType.TradeOperationComplete);
    }

    private static readonly AccessTools.FieldRef<TarkovApplication, MainMenuShowOperation> _menuOperationField = AccessTools.FieldRefAccess<
        TarkovApplication,
        MainMenuShowOperation
    >("_menuOperation");
}
