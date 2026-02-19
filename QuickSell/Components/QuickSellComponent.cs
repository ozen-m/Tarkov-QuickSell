using System.Diagnostics;
using System.Threading.Tasks;
using Comfort.Common;
using EFT.InventoryLogic;
using EFT.UI;
using QuickSell.Controller;
using QuickSell.Patches;
using UnityEngine;

namespace QuickSell.Components;

public class QuickSellComponent : MonoBehaviour
{
    private readonly Stopwatch _lastButtonPressed = Stopwatch.StartNew();

    private Task _currentTask;
    private bool IsSelling => !_currentTask?.IsCompleted ?? false;

    public void Update()
    {
        if (IsSelling)
        {
            return;
        }

#pragma warning disable CS0618 // Type or member is obsolete
        if (GClass2340.InRaid)
        {
            return;
        }
#pragma warning restore CS0618 // Type or member is obsolete

        if (Singleton<MenuUI>.Instantiated &&
            Singleton<MenuUI>.Instance.HideoutAreaTransferItemsScreen.isActiveAndEnabled)
        {
            return;
        }

        if (_lastButtonPressed.ElapsedMilliseconds < 150f)
        {
            return;
        }

        if (Input.GetKeyDown(QuickSell.KeybindFlea.Value.MainKey))
        {
            Item item = GridItemHandler.HoveredItem;
            if (item == null)
            {
                return;
            }

            _currentTask = QuickSellController.UIFixesHandlerAsync(QuickSellController.SellFleaAsync, item);
            _lastButtonPressed.Restart();
            GridItemHandler.HoveredItem = null;
            return;
        }

        if (Input.GetKeyDown(QuickSell.KeybindTraders.Value.MainKey))
        {
            Item item = GridItemHandler.HoveredItem;
            if (item == null)
            {
                return;
            }

            _currentTask = QuickSellController.UIFixesHandlerAsync(QuickSellController.SellTraderAsync, item);
            _lastButtonPressed.Restart();
            GridItemHandler.HoveredItem = null;
        }
    }
}
