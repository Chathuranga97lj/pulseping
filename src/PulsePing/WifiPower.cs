// One-click switch for the Wi-Fi power saving the README's tip describes:
//   1. the power plan's Wireless Adapter Settings > Power Saving Mode (plugged in and on battery), no admin rights needed;
//   2. Device Manager's "Allow the computer to turn off this device to save power" for each Wi-Fi adapter, which needs them.
// For part 2 PulsePing starts itself again with the "runas" verb and the hidden --wifi-power switch, so Windows shows
// one UAC prompt per click. The values from before are kept as WifiPowerBackup= in settings.ini, for Restore.
// All of this feature's user-visible text is in this file.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PulsePing
{
    /// <summary>What Restore puts back, stored as "plan GUID;AC index;DC index;device|device". Empty = nothing to restore.</summary>
    sealed class WifiPowerBackup
    {
        public string Scheme = "";      // power plan whose Power Saving Mode PulsePing changed; empty = plan not changed
        public int Ac = -1, Dc = -1;    // its values before the change, 0 (Maximum Performance) to 3 (Maximum Power Saving)
        public List<string> Devices = new List<string>();   // device instance IDs whose box PulsePing unticked

        public bool IsEmpty
        {
            get { return Scheme.Length == 0 && Devices.Count == 0; }
        }

        public override string ToString()
        {
            if (IsEmpty) return "";
            return Scheme + ";" + Ac + ";" + Dc + ";" + string.Join("|", Devices.ToArray());
        }

        /// <summary>Reads ToString's format. A malformed plan part or device ID is left out.</summary>
        public static WifiPowerBackup Parse(string s)
        {
            WifiPowerBackup b = new WifiPowerBackup();
            string[] p = (s ?? "").Split(';');
            if (p.Length != 4) return b;
            Guid g;
            int ac, dc;
            if (Guid.TryParse(p[0], out g) && int.TryParse(p[1], out ac) && int.TryParse(p[2], out dc) &&
                ac >= 0 && ac <= 3 && dc >= 0 && dc <= 3)
            {
                b.Scheme = g.ToString();
                b.Ac = ac;
                b.Dc = dc;
            }
            foreach (string d in p[3].Split('|'))
                if (WifiPower.IsDeviceId(d) && !b.Devices.Contains(d)) b.Devices.Add(d);
            return b;
        }
    }

    sealed class WifiPowerState
    {
        public bool HasWifi;
        public string Scheme;           // active power plan; null if its Power Saving Mode can't be read
        public int Ac = -1, Dc = -1;
        public List<string> DevicesOn = new List<string>();   // Wi-Fi adapters whose "Allow the computer to turn off" box is ticked

        public bool PlanSaves
        {
            get { return Ac > 0 || Dc > 0; }
        }

        public bool SavingOn
        {
            get { return PlanSaves || DevicesOn.Count > 0; }
        }
    }

    static class WifiPower
    {
        // ---------- user-visible text
        const string MenuOn = "Wi-Fi power saving: on", MenuOff = "Wi-Fi power saving: off";
        const string MenuPlan = " (power plan)", MenuAdapter = " (adapter)", MenuBoth = " (power plan and adapter)";
        const string MenuStateTip = "Power saving makes the Wi-Fi adapter doze between packets, which causes latency spikes.";
        const string MenuTurnOff = "Turn off Wi-Fi power saving";
        const string MenuTurnOffTip = "Sets the power plan's Wi-Fi Power Saving Mode to Maximum Performance, and unticks\n" +
            "\"Allow the computer to turn off this device to save power\" for the Wi-Fi adapter.\n" +
            "Windows asks for administrator permission for the adapter part.";
        const string MenuRestore = "Restore Wi-Fi power saving";
        const string MenuRestoreTip = "Puts back the settings from before PulsePing turned power saving off.";
        const string MenuNothingTip = "Nothing to restore: PulsePing hasn't changed these settings.";
        const string PartPlan = "power plan", PartAdapter = "adapter";
        const string TurnedOff = "Wi-Fi power saving turned off: ", Restored = "Wi-Fi power saving restored: ";
        const string NotTurnedOff = "Wi-Fi power saving not turned off: ", NotRestored = "Wi-Fi power saving not restored: ";
        const string AlreadyOff = "Wi-Fi power saving is already off";
        const string PlanFailed = "could not change the power plan";
        const string AdapterDeclined = "adapter setting not changed (administrator permission declined)";
        const string AdapterFailed = "could not change the adapter setting";
        const string AdapterGone = "the Wi-Fi adapter it changed is no longer installed";

        // ---------- the hidden switch for the elevated run
        public const string Switch = "--wifi-power";
        public const int ExitOk = 0, ExitFailed = 1, ExitBadArgs = 2, Declined = -1;

        // powercfg /q: subgroup Wireless Adapter Settings, setting Power Saving Mode. Index 0 = Maximum Performance.
        static readonly Guid SubGroup = new Guid("19cbb8fa-5279-450e-9fac-8a3d5fedd0c1");
        static readonly Guid Setting = new Guid("12bbebe6-58d6-4636-95bb-3217ef867c1a");
        const string NetClassKey = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}";

        static volatile bool busy;

        // The state the Adapter menu shows. Reading it runs a WMI query that can take a second,
        // so it's read in the background (at startup and after each change), never while the menu opens.
        static volatile WifiPowerState last;
        static int refreshing;

        /// <summary>Reads the state again on a worker thread, for the next time the menu opens.</summary>
        public static void Refresh()
        {
            if (Interlocked.Exchange(ref refreshing, 1) == 1) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { last = Read(); }
                catch { }
                finally { Interlocked.Exchange(ref refreshing, 0); }
            });
        }

        /// <summary>True for "--wifi-power ..." - the elevated run started by StartElevated.</summary>
        public static bool IsHelperCall(string[] args)
        {
            return args.Length > 0 && string.Equals(args[0], Switch, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>A plausible device instance ID: no quotes or separators that would break the switch or settings.ini.</summary>
        public static bool IsDeviceId(string s)
        {
            return !string.IsNullOrEmpty(s) && s.Length < 400 && s.IndexOf('\\') > 0 && !s.EndsWith("\\") &&
                s.IndexOfAny(new char[] { '"', ';', '|', '\r', '\n' }) < 0;
        }

        /// <summary>Parses "--wifi-power on|off id...". On a mistake, returns null and sets error.</summary>
        public static List<string> ParseHelperArgs(string[] args, out bool enable, out string error)
        {
            enable = false;
            error = null;
            if (!IsHelperCall(args) || args.Length < 3)
            {
                error = Switch + " needs on or off and at least one device.";
                return null;
            }
            string v = args[1].ToLowerInvariant();
            if (v != "on" && v != "off")
            {
                error = "Unknown value '" + args[1] + "'. Use on or off.";
                return null;
            }
            enable = v == "on";
            List<string> ids = new List<string>();
            for (int i = 2; i < args.Length; i++)
            {
                if (!IsDeviceId(args[i]))
                {
                    error = "'" + args[i] + "' is not a device instance ID.";
                    return null;
                }
                if (!ids.Contains(args[i])) ids.Add(args[i]);
            }
            return ids;
        }

        /// <summary>The elevated run: ticks (on) or unticks (off) the box for the given Wi-Fi adapters. No window.</summary>
        public static int RunHelper(string[] args)
        {
            bool enable;
            string error;
            List<string> ids = ParseHelperArgs(args, out enable, out error);
            if (ids == null) return ExitBadArgs;
            List<string> wifi = WifiDevices();
            foreach (string id in ids)
                if (IndexOf(wifi, id) < 0) return ExitBadArgs;   // only ever touch Wi-Fi adapters
            int left = ids.Count;
            try
            {
                ForEachDevice(delegate (string id, ManagementObject o)
                {
                    if (IndexOf(ids, id) < 0) return;
                    o["Enable"] = enable;
                    o.Put();
                    left--;
                });
            }
            catch
            {
                return ExitFailed;
            }
            return left == 0 ? ExitOk : ExitFailed;
        }

        // ---------- reading the current state

        public static WifiPowerState Read()
        {
            WifiPowerState s = new WifiPowerState();
            List<string> wifi = WifiDevices();
            s.HasWifi = wifi.Count > 0;
            if (!s.HasWifi) return s;
            try
            {
                ForEachDevice(delegate (string id, ManagementObject o)
                {
                    int i = IndexOf(wifi, id);
                    if (i >= 0 && true.Equals(o["Enable"])) s.DevicesOn.Add(wifi[i]);
                });
            }
            catch { }
            Guid scheme = ActiveScheme();
            if (scheme != Guid.Empty && ReadPlan(scheme, out s.Ac, out s.Dc)) s.Scheme = scheme.ToString();
            return s;
        }

        /// <summary>Device instance IDs of the Wi-Fi adapters that are present, leaving out virtual ones such as Wi-Fi Direct.</summary>
        static List<string> WifiDevices()
        {
            List<string> ids = new List<string>();
            try
            {
                List<string> guids = new List<string>();
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) guids.Add(ni.Id);
                if (guids.Count == 0) return ids;
                using (RegistryKey cls = Registry.LocalMachine.OpenSubKey(NetClassKey))
                {
                    foreach (string sub in cls.GetSubKeyNames())
                    {
                        try
                        {
                            using (RegistryKey k = cls.OpenSubKey(sub))
                            {
                                string id = k.GetValue("DeviceInstanceID") as string;
                                if (IndexOf(guids, k.GetValue("NetCfgInstanceId") as string) >= 0 && IsDeviceId(id) &&
                                    !id.StartsWith("{") && !id.StartsWith("ROOT\\", StringComparison.OrdinalIgnoreCase) &&
                                    !id.StartsWith("SW", StringComparison.OrdinalIgnoreCase)) ids.Add(id);
                            }
                        }
                        catch { }   // e.g. the Properties key, which users can't open
                    }
                }
            }
            catch { }
            return ids;
        }

        static int IndexOf(List<string> list, string s)
        {
            for (int i = 0; i < list.Count; i++)
                if (string.Equals(list[i], s, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        /// <summary>
        /// Calls f for each device with a Power Management tab, with its device instance ID. MSPower_DeviceEnable.Enable is
        /// Device Manager's "Allow the computer to turn off this device" box; reading it needs no admin rights, writing does.
        /// </summary>
        static void ForEachDevice(Action<string, ManagementObject> f)
        {
            using (ManagementObjectSearcher q = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM MSPower_DeviceEnable"))
            using (ManagementObjectCollection all = q.Get())
            {
                foreach (ManagementObject o in all)
                {
                    using (o)
                    {
                        string name = o["InstanceName"] as string ?? "";
                        if (name.EndsWith("_0")) f(name.Substring(0, name.Length - 2), o);
                    }
                }
            }
        }

        // ---------- power plan

        [DllImport("powrprof.dll")]
        static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);

        [DllImport("powrprof.dll")]
        static extern uint PowerSetActiveScheme(IntPtr root, ref Guid scheme);

        [DllImport("powrprof.dll")]
        static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint value);

        [DllImport("powrprof.dll")]
        static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint value);

        [DllImport("powrprof.dll")]
        static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);

        [DllImport("powrprof.dll")]
        static extern uint PowerWriteDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);

        [DllImport("kernel32.dll")]
        static extern IntPtr LocalFree(IntPtr p);

        static Guid ActiveScheme()
        {
            try
            {
                IntPtr p;
                if (PowerGetActiveScheme(IntPtr.Zero, out p) != 0) return Guid.Empty;
                try { return (Guid)Marshal.PtrToStructure(p, typeof(Guid)); }
                finally { LocalFree(p); }
            }
            catch { return Guid.Empty; }
        }

        static bool ReadPlan(Guid scheme, out int ac, out int dc)
        {
            Guid sub = SubGroup, set = Setting;
            uint a, d;
            ac = dc = -1;
            if (PowerReadACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, out a) != 0 ||
                PowerReadDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, out d) != 0) return false;
            ac = (int)a;
            dc = (int)d;
            return true;
        }

        /// <summary>Writes both values; the active plan is applied again so the change takes effect now.</summary>
        static bool WritePlan(Guid scheme, int ac, int dc)
        {
            try
            {
                Guid sub = SubGroup, set = Setting;
                if (PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, (uint)ac) != 0 ||
                    PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref sub, ref set, (uint)dc) != 0) return false;
                return scheme != ActiveScheme() || PowerSetActiveScheme(IntPtr.Zero, ref scheme) == 0;
            }
            catch { return false; }
        }

        // ---------- turning it off and restoring

        /// <summary>
        /// Starts this exe again elevated with the hidden switch and waits for it. Returns its exit code,
        /// or Declined if the user said No to the UAC prompt.
        /// </summary>
        static int StartElevated(bool enable, List<string> ids)
        {
            StringBuilder a = new StringBuilder(Switch + (enable ? " on" : " off"));
            foreach (string id in ids) a.Append(" \"").Append(id).Append('"');
            ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, a.ToString());
            psi.UseShellExecute = true;
            psi.Verb = "runas";
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            try
            {
                using (Process p = Process.Start(psi))
                {
                    if (p == null || !p.WaitForExit(60000)) return ExitFailed;
                    return p.ExitCode;
                }
            }
            catch (Win32Exception ex)
            {
                return ex.NativeErrorCode == 1223 ? Declined : ExitFailed;   // ERROR_CANCELLED
            }
            catch
            {
                return ExitFailed;
            }
        }

        /// <summary>
        /// Turns Wi-Fi power saving off, or restores what backup holds, and updates backup to match. Call it off the UI
        /// thread: it can wait for a UAC prompt. Returns the line for the activity log; ok is false if a part failed.
        /// </summary>
        public static string Change(bool restore, WifiPowerBackup b, out bool ok)
        {
            busy = true;
            try
            {
                List<string> done = new List<string>();
                string problem = null;
                if (restore)
                {
                    if (b.Scheme.Length > 0)
                    {
                        if (WritePlan(new Guid(b.Scheme), b.Ac, b.Dc))
                        {
                            done.Add(PartPlan);
                            b.Scheme = "";
                            b.Ac = b.Dc = -1;
                        }
                        else problem = PlanFailed;
                    }
                    if (b.Devices.Count > 0)
                    {
                        // An adapter that was removed since can't be restored; don't let it block the others forever.
                        List<string> wifi = WifiDevices(), present = new List<string>();
                        foreach (string id in b.Devices)
                            if (IndexOf(wifi, id) >= 0) present.Add(id);
                        if (present.Count == 0)
                        {
                            b.Devices.Clear();
                            problem = Join(problem, AdapterGone);
                        }
                        else
                        {
                            int code = StartElevated(true, present);
                            if (code == ExitOk)
                            {
                                done.Add(PartAdapter);
                                if (present.Count < b.Devices.Count) problem = Join(problem, AdapterGone);
                                b.Devices.Clear();
                            }
                            else problem = Join(problem, code == Declined ? AdapterDeclined : AdapterFailed);
                        }
                    }
                }
                else
                {
                    WifiPowerState s = Read();
                    if (s.PlanSaves)
                    {
                        if (WritePlan(new Guid(s.Scheme), 0, 0))
                        {
                            done.Add(PartPlan);
                            if (b.Scheme.Length == 0)   // keep the first originals if it's turned off twice
                            {
                                b.Scheme = s.Scheme;
                                b.Ac = s.Ac;
                                b.Dc = s.Dc;
                            }
                        }
                        else problem = PlanFailed;
                    }
                    if (s.DevicesOn.Count > 0)
                    {
                        int code = StartElevated(false, s.DevicesOn);
                        if (code == ExitOk)
                        {
                            done.Add(PartAdapter);
                            foreach (string id in s.DevicesOn)
                                if (IndexOf(b.Devices, id) < 0) b.Devices.Add(id);
                        }
                        else problem = Join(problem, code == Declined ? AdapterDeclined : AdapterFailed);
                    }
                    if (done.Count == 0 && problem == null) problem = AlreadyOff;
                }
                ok = problem == null || problem == AlreadyOff;
                if (done.Count == 0)
                {
                    if (problem == null) return MenuNothingTip;
                    return problem == AlreadyOff ? problem : (restore ? NotRestored : NotTurnedOff) + problem;
                }
                string msg = (restore ? Restored : TurnedOff) + string.Join(" and ", done.ToArray());
                return problem == null ? msg : msg + "; " + problem;
            }
            finally
            {
                try { last = Read(); }   // the menu shows the new state next time
                catch { }
                busy = false;
            }
        }

        static string Join(string a, string b)
        {
            return a == null ? b : a + "; " + b;
        }

        // ---------- menu

        /// <summary>
        /// Adds the state and the Turn off / Restore items to a menu (the Adapter menu). Adds nothing on a PC without Wi-Fi.
        /// change(restore) is called on a click.
        /// </summary>
        public static void AddMenuItems(ToolStripItemCollection items, string backup, Action<bool> change)
        {
            WifiPowerState s = last;
            if (s == null) { s = Read(); last = s; }   // only if the startup read hasn't finished yet
            else Refresh();                             // pick up changes made outside PulsePing
            if (!s.HasWifi) return;
            WifiPowerBackup b = WifiPowerBackup.Parse(backup);
            items.Add(new ToolStripSeparator());

            string state = s.SavingOn ? MenuOn + (!s.PlanSaves ? MenuAdapter : s.DevicesOn.Count == 0 ? MenuPlan : MenuBoth) : MenuOff;
            ToolStripMenuItem title = new ToolStripMenuItem(state);
            title.Enabled = false;
            title.ToolTipText = MenuStateTip;
            items.Add(title);

            Image shield = null;
            try { shield = SystemIcons.Shield.ToBitmap(); }
            catch { }
            ToolStripMenuItem off = new ToolStripMenuItem(MenuTurnOff, s.DevicesOn.Count > 0 ? shield : null,
                delegate { change(false); });
            off.Enabled = s.SavingOn && !busy;
            off.ToolTipText = MenuTurnOffTip;
            items.Add(off);

            ToolStripMenuItem restore = new ToolStripMenuItem(MenuRestore, b.Devices.Count > 0 ? shield : null,
                delegate { change(true); });
            restore.Enabled = !b.IsEmpty && !busy;
            restore.ToolTipText = b.IsEmpty ? MenuNothingTip : MenuRestoreTip;
            items.Add(restore);
        }
    }
}
