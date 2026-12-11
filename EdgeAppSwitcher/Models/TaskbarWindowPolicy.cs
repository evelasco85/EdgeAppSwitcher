namespace EdgeAppSwitcher.Models;

// AI Agent Generated(for Enrico): keep shell eligibility decisions independently testable.
public static class TaskbarWindowPolicy
{
    public static bool IsEligible(bool visible, bool cloaked, bool shell, bool ownProcess, long extendedStyle, bool hasOwner)
    {
        // AI Agent Generated(for Enrico): exclude background/tool windows while retaining minimized taskbar apps.
        const long toolWindow = 0x00000080, appWindow = 0x00040000, noActivate = 0x08000000;
        if (!visible || cloaked || shell || ownProcess || (extendedStyle & toolWindow) != 0) return false;
        if ((extendedStyle & appWindow) != 0) return true;
        return !hasOwner && (extendedStyle & noActivate) == 0;
    }
}
