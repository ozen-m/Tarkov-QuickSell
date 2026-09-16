using EFT.Communications;
using TMPro;
using UnityEngine.EventSystems;

namespace QuickSell.Utils;

public static class CommonUtils
{
    public static void SendNotification(string text)
    {
        NotificationManager.DisplayMessageNotification(text, ENotificationDurationType.Long);
    }

    public static void SendError(string text)
    {
        NotificationManager.DisplayWarningNotification(text, ENotificationDurationType.Long);
    }

    // Thank you Tyfon!
    public static bool TextboxActive()
    {
        return EventSystem.current != null
            && EventSystem.current.currentSelectedGameObject != null
            && EventSystem.current.currentSelectedGameObject.activeInHierarchy
            && EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null;
    }
}
