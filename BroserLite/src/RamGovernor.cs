using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;

namespace BroserLite
{
    public static class RamGovernor
    {
        public const int TargetMaxRamMb = 185;

        [DllImport("psapi.dll", SetLastError = true)]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(
            IntPtr ProcessHandle,
            int ProcessInformationClass,
            out VM_COUNTERS_EX2 ProcessInformation,
            int ProcessInformationLength,
            out int ReturnLength);

        [StructLayout(LayoutKind.Sequential)]
        private struct VM_COUNTERS_EX2
        {
            public UIntPtr PeakVirtualSize;
            public UIntPtr VirtualSize;
            public uint PageFaultCount;
            public UIntPtr PeakWorkingSetSize;
            public UIntPtr WorkingSetSize;
            public UIntPtr QuotaPeakPagedPoolUsage;
            public UIntPtr QuotaPagedPoolUsage;
            public UIntPtr QuotaPeakNonPagedPoolUsage;
            public UIntPtr QuotaNonPagedPoolUsage;
            public UIntPtr PagefileUsage;
            public UIntPtr PeakPagefileUsage;
            public UIntPtr PrivateUsage;
            public UIntPtr PrivateWorkingSetSize;
            public ulong SharedCommitUsage;
        }

        private static DateTime _lastAutoTrim = DateTime.MinValue;

        public static string GetOptimalBrowserArguments()
        {
            // Engineered to cap Chromium process sprawl & V8 heap while keeping 1080p60 YouTube hardware decoding smooth
            return string.Join(" ", new string[]
            {
                "--renderer-process-limit=1",
                "--process-per-site",
                "--disable-site-isolation-trials",
                "--disk-cache-size=33554432",
                "--media-cache-size=16777216",
                "--js-flags=\"--max-old-space-size=128 --optimize-for-size\"",
                "--disable-background-networking",
                "--disable-component-update",
                "--disable-domain-reliability",
                "--disable-sync",
                "--disable-default-apps",
                "--no-pings",
                "--enable-features=NetworkServiceInProcess2,IntensiveWakeUpThrottling,QuickIntensiveWakeUpThrottlingAfterLoading",
                "--disable-features=AudioServiceOutOfProcess,msSmartScreenProtection,msEdgeSidebarV2,Translate,BackForwardCache,MediaRouter,OptimizationHints,SpareRendererForSitePerProcess,Prerender2,InterestFeedContentSuggestions"
            });
        }

        private static long GetProcessPrivateWorkingSetBytes(Process proc)
        {
            try
            {
                VM_COUNTERS_EX2 counters;
                int retLen;
                int status = NtQueryInformationProcess(
                    proc.Handle,
                    3, // ProcessVmCounters
                    out counters,
                    Marshal.SizeOf(typeof(VM_COUNTERS_EX2)),
                    out retLen);

                if (status == 0 && counters.PrivateWorkingSetSize.ToUInt64() > 0)
                {
                    return (long)counters.PrivateWorkingSetSize.ToUInt64();
                }
            }
            catch { }

            try
            {
                return proc.WorkingSet64;
            }
            catch
            {
                return 0;
            }
        }

        public static int MeasureTotalRamMb(CoreWebView2Environment env)
        {
            long totalBytes = 0;
            HashSet<int> countedPids = new HashSet<int>();

            try
            {
                using (Process self = Process.GetCurrentProcess())
                {
                    countedPids.Add(self.Id);
                    totalBytes += GetProcessPrivateWorkingSetBytes(self);
                }
            }
            catch { }

            if (env != null)
            {
                try
                {
                    IReadOnlyList<CoreWebView2ProcessInfo> infos = env.GetProcessInfos();
                    for (int i = 0; i < infos.Count; i++)
                    {
                        int pid = infos[i].ProcessId;
                        if (pid <= 0 || !countedPids.Add(pid))
                            continue;
                        try
                        {
                            using (Process child = Process.GetProcessById(pid))
                            {
                                totalBytes += GetProcessPrivateWorkingSetBytes(child);
                            }
                        }
                        catch { }
                    }
                }
                catch { }
            }

            int mb = (int)Math.Round(totalBytes / (1024.0 * 1024.0));
            return Math.Max(8, mb);
        }

        public static void TrimWorkingSets(CoreWebView2Environment env, bool force)
        {
            if (!force && (DateTime.UtcNow - _lastAutoTrim).TotalSeconds < 12)
                return;

            _lastAutoTrim = DateTime.UtcNow;

            try
            {
                GC.Collect(1, GCCollectionMode.Optimized, false);
                using (Process self = Process.GetCurrentProcess())
                {
                    EmptyWorkingSet(self.Handle);
                }
            }
            catch { }

            if (env != null)
            {
                try
                {
                    IReadOnlyList<CoreWebView2ProcessInfo> infos = env.GetProcessInfos();
                    for (int i = 0; i < infos.Count; i++)
                    {
                        int pid = infos[i].ProcessId;
                        if (pid <= 0)
                            continue;
                        try
                        {
                            using (Process child = Process.GetProcessById(pid))
                            {
                                EmptyWorkingSet(child.Handle);
                            }
                        }
                        catch { }
                    }
                }
                catch { }
            }
        }
    }
}
