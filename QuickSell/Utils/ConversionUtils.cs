using UnityEngine;

namespace QuickSell.Utils;

public static class ConversionUtils
{
    public static int ConvertFromUsd(float value)
    {
        return (int)Mathf.Round(value * 120f);
    }

    public static int ConvertFromEur(float value)
    {
        return (int)Mathf.Round(value * 133f);
    }
}
