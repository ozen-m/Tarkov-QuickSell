using EFT;
using EFT.Communications;

namespace QuickSell.Utils;

public static class CommonUtils
{
    public static void SendNotification(string text)
    {
        NotificationManagerClass.DisplayMessageNotification(text, ENotificationDurationType.Long);
    }

    public static void SendError(string text)
    {
        NotificationManagerClass.DisplayWarningNotification(text, ENotificationDurationType.Long);
    }
}
