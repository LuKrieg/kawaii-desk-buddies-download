using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;

namespace KawaiiCompanion
{
    public class BuddyWindowInfo
    {
        public bool Found { get; set; }
        public IntPtr Handle { get; set; }
        public Win32Interop.RECT PhysicalRect { get; set; }
        public Rect DipRect { get; set; }
        public string ProcessName { get; set; }
    }

    public class BuddyTracker
    {
        private readonly uint _currentPid;
        private IntPtr _cachedHandle = IntPtr.Zero;
        private DateTime _lastProcessScan = DateTime.MinValue;
        private HashSet<uint> _buddyPids = new HashSet<uint>();

        public BuddyTracker()
        {
            _currentPid = (uint)Process.GetCurrentProcess().Id;
        }

        public BuddyWindowInfo FindBuddy(double dpiScaleX, double dpiScaleY)
        {
            if (dpiScaleX <= 0.01) dpiScaleX = 1.0;
            if (dpiScaleY <= 0.01) dpiScaleY = 1.0;

            // Fast path: verify cached window handle first
            if (_cachedHandle != IntPtr.Zero)
            {
                if (IsValidBuddyCandidate(_cachedHandle))
                {
                    Win32Interop.RECT rect;
                    if (Win32Interop.GetWindowRect(_cachedHandle, out rect) && rect.Width >= 60 && rect.Height >= 60)
                    {
                        return BuildInfo(_cachedHandle, rect, dpiScaleX, dpiScaleY, "KawaiiDeskBuddies");
                    }
                }
                _cachedHandle = IntPtr.Zero;
            }

            // Refresh candidate PIDs every 1.2 seconds
            if ((DateTime.UtcNow - _lastProcessScan).TotalMilliseconds > 1200)
            {
                RefreshBuddyPids();
                _lastProcessScan = DateTime.UtcNow;
            }

            if (_buddyPids.Count == 0)
            {
                return new BuddyWindowInfo { Found = false };
            }

            IntPtr bestHandle = IntPtr.Zero;
            int bestScore = int.MinValue;
            Win32Interop.RECT bestRect = new Win32Interop.RECT();

            Win32Interop.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint pid;
                Win32Interop.GetWindowThreadProcessId(hWnd, out pid);
                if (pid == _currentPid || !_buddyPids.Contains(pid))
                {
                    return true;
                }

                if (!Win32Interop.IsWindowVisible(hWnd) || Win32Interop.IsIconic(hWnd))
                {
                    return true;
                }

                Win32Interop.RECT r;
                if (!Win32Interop.GetWindowRect(hWnd, out r))
                {
                    return true;
                }

                if (r.Width < 60 || r.Height < 60)
                {
                    return true;
                }

                int score = ScoreWindow(hWnd, r);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestHandle = hWnd;
                    bestRect = r;
                }
                return true;
            }, IntPtr.Zero);

            if (bestHandle != IntPtr.Zero && bestScore > 0)
            {
                _cachedHandle = bestHandle;
                return BuildInfo(bestHandle, bestRect, dpiScaleX, dpiScaleY, "KawaiiDeskBuddies");
            }

            return new BuddyWindowInfo { Found = false };
        }

        private void RefreshBuddyPids()
        {
            HashSet<uint> pids = new HashSet<uint>();
            try
            {
                Process[] all = Process.GetProcesses();
                for (int i = 0; i < all.Length; i++)
                {
                    Process p = all[i];
                    try
                    {
                        uint pid = (uint)p.Id;
                        if (pid == _currentPid) continue;
                        string name = p.ProcessName;
                        if (string.IsNullOrEmpty(name)) continue;

                        string lower = name.ToLowerInvariant();
                        // Match KawaiiDeskBuddies.exe (exclude any companion instance)
                        if (lower.Contains("kawaii") && !lower.Contains("companion"))
                        {
                            pids.Add(pid);
                        }
                        else if (lower.Contains("deskbudd") && !lower.Contains("companion"))
                        {
                            pids.Add(pid);
                        }
                    }
                    catch
                    {
                        // Ignore inaccessible system processes
                    }
                    finally
                    {
                        try { p.Dispose(); } catch { }
                    }
                }
            }
            catch
            {
                // Ignore
            }
            _buddyPids = pids;
        }

        private bool IsValidBuddyCandidate(IntPtr hWnd)
        {
            if (!Win32Interop.IsWindow(hWnd) || !Win32Interop.IsWindowVisible(hWnd) || Win32Interop.IsIconic(hWnd))
                return false;

            Win32Interop.RECT r;
            if (!Win32Interop.GetWindowRect(hWnd, out r))
                return false;

            return ScoreWindow(hWnd, r) > 0;
        }

        private int ScoreWindow(IntPtr hWnd, Win32Interop.RECT r)
        {
            int style = Win32Interop.GetWindowLong(hWnd, Win32Interop.GWL_STYLE);
            int exStyle = Win32Interop.GetWindowLong(hWnd, Win32Interop.GWL_EXSTYLE);
            string title = Win32Interop.GetTitle(hWnd).ToLowerInvariant();

            bool hasCaption = (style & Win32Interop.WS_CAPTION) == Win32Interop.WS_CAPTION;
            bool isTopmost = (exStyle & Win32Interop.WS_EX_TOPMOST) != 0;
            bool isLayered = (exStyle & Win32Interop.WS_EX_LAYERED) != 0;

            // Exclude the larger Settings dialog window when it is open
            if (hasCaption && (title.Contains("setting") || title.Contains("ajuste") || title.Contains("config") || r.Width > 680))
            {
                return -100;
            }

            // Exclude huge fullscreen helper windows
            if (r.Width > 1100 && r.Height > 700)
            {
                return -50;
            }

            int score = 20;
            if (isTopmost) score += 100;
            if (!hasCaption) score += 65;
            if (isLayered) score += 35;
            if (r.Width >= 90 && r.Width <= 620 && r.Height >= 90 && r.Height <= 620) score += 40;

            return score;
        }

        private static BuddyWindowInfo BuildInfo(IntPtr handle, Win32Interop.RECT rect, double dpiScaleX, double dpiScaleY, string processName)
        {
            Rect dipRect = new Rect(
                rect.Left / dpiScaleX,
                rect.Top / dpiScaleY,
                rect.Width / dpiScaleX,
                rect.Height / dpiScaleY
            );
            return new BuddyWindowInfo
            {
                Found = true,
                Handle = handle,
                PhysicalRect = rect,
                DipRect = dipRect,
                ProcessName = processName
            };
        }
    }
}
