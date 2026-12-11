namespace EdgeAppSwitcher.Models;

// AI Agent Generated(for Enrico): use device-independent widths for readable touch tiles on any display.
public static class OverviewLayout
{
    public static int ColumnsForWidth(double width)
    {
        // AI Agent Generated(for Enrico): allow a single column on small windows and more on an EDGE display.
        if (!double.IsFinite(width) || width <= 0) return 1;
        return Math.Clamp((int)Math.Floor((width - 28 + 12) / (240 + 12)), 1, 12);
    }
}
