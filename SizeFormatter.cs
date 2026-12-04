using System;
using System.Globalization;

namespace DiskSpace;

// Formats byte counts as readable strings: B, KB, MB, GB, TB, PB, EB (1024-based).
public static class SizeFormatter
{
    private static readonly string[] Units = { "B", "KB", "MB", "GB", "TB", "PB", "EB" };

    public static string Format(long bytes)
    {
        if (bytes < 0) bytes = 0; // never show negative
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < Units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        if (unit == 0)
            return bytes.ToString(CultureInfo.CurrentCulture) + " B";

        return value.ToString("0.##", CultureInfo.CurrentCulture) + " " + Units[unit];
    }
}
