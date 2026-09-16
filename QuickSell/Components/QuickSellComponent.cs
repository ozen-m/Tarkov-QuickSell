using System.Threading.Tasks;
using EFT;
using QuickSell.Controller;
using QuickSell.Patches;
using QuickSell.Utils;
using UnityEngine;

namespace QuickSell.Components;

public class QuickSellComponent : MonoBehaviour
{
    private const float DebounceInterval = 0.15f;
    private float _debounce = -1f;

    private Task _currentTask;
    private bool IsSelling => !_currentTask?.IsCompleted ?? false;

    public void Update()
    {
        if (IsSelling)
        {
            return;
        }
#pragma warning disable CS0618 // Type or member is obsolete
        if (InGameStatus.InRaid)
        {
            return;
        }
#pragma warning restore CS0618 // Type or member is obsolete
        if (_debounce > Time.time)
        {
            return;
        }

        if (
            Input.GetKeyDown(QuickSell.KeybindFlea.Value.MainKey)
            && GridItemHandler.HoveredItem is not null
            && !CommonUtils.TextboxActive()
        )
        {
            _currentTask = QuickSellController.UIFixesHandlerAsync(QuickSellController.SellFleaAsync, GridItemHandler.HoveredItem);
        }
        else if (
            Input.GetKeyDown(QuickSell.KeybindTraders.Value.MainKey)
            && GridItemHandler.HoveredItem is not null
            && !CommonUtils.TextboxActive()
        )
        {
            _currentTask = QuickSellController.UIFixesHandlerAsync(QuickSellController.SellTraderAsync, GridItemHandler.HoveredItem);
        }
        else
        {
            return;
        }

        _debounce = Time.time + DebounceInterval;
        GridItemHandler.HoveredItem = null;
    }
}
