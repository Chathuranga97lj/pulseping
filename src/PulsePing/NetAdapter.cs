// A network adapter that probes can be sent from (Adapter= in settings.ini, --adapter on the command line).

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PulsePing
{
    sealed class NetAdapter
    {
        public string Id;           // NetworkInterface.Id, a GUID like {4D36E972-...}
        public string Name;         // "Wi-Fi", "Ethernet", ...
        public string Description;  // the driver's name
        public string Kind = "Network";
        public IPAddress V4, V6;    // source addresses (null if the adapter has none of that kind)
        public IPAddress Gateway;   // IPv4 router, or null

        /// <summary>The address to send from for a target of this family, or null if the adapter has none.</summary>
        public IPAddress SourceFor(AddressFamily family)
        {
            return family == AddressFamily.InterNetworkV6 ? V6 : V4;
        }

        /// <summary>"Wi-Fi (192.168.1.6)"</summary>
        public override string ToString()
        {
            return Name + " (" + (V4 ?? V6) + ")";
        }

        public static string KindOf(NetworkInterfaceType t)
        {
            if (t == NetworkInterfaceType.Wireless80211) return "Wi-Fi";
            if (t == NetworkInterfaceType.Ethernet || t == NetworkInterfaceType.GigabitEthernet ||
                t == NetworkInterfaceType.FastEthernetT) return "Ethernet";
            return "Network";
        }

        /// <summary>Adapters that are up and have an address to send from, in Windows' order.</summary>
        public static List<NetAdapter> List()
        {
            List<NetAdapter> list = new List<NetAdapter>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    IPInterfaceProperties props = ni.GetIPProperties();
                    if (props == null) continue;
                    NetAdapter a = new NetAdapter();
                    a.Id = ni.Id;
                    a.Name = ni.Name;
                    a.Description = ni.Description;
                    a.Kind = KindOf(ni.NetworkInterfaceType);
                    foreach (UnicastIPAddressInformation u in props.UnicastAddresses)
                    {
                        IPAddress ip = u.Address;
                        if (ip.AddressFamily == AddressFamily.InterNetwork && a.V4 == null &&
                            !ip.ToString().StartsWith("169.254.")) a.V4 = ip;   // skip "no DHCP" addresses
                        else if (ip.AddressFamily == AddressFamily.InterNetworkV6 && a.V6 == null &&
                            !ip.IsIPv6LinkLocal && !IPAddress.IsLoopback(ip)) a.V6 = ip;
                    }
                    foreach (GatewayIPAddressInformation gw in props.GatewayAddresses)
                    {
                        if (gw.Address != null && gw.Address.AddressFamily == AddressFamily.InterNetwork &&
                            !IPAddress.Any.Equals(gw.Address))
                        {
                            a.Gateway = gw.Address;
                            break;
                        }
                    }
                    if (a.V4 != null || a.V6 != null) list.Add(a);
                }
            }
            catch { }
            return list;
        }

        /// <summary>
        /// Finds an adapter by Id (with or without braces), then by its name, then by its description,
        /// ignoring case. Failing those, a name that contains the text, if only one does. Null if none match.
        /// </summary>
        public static NetAdapter Match(IList<NetAdapter> list, string query)
        {
            string q = (query ?? "").Trim();
            if (q.Length == 0 || list == null) return null;
            string bare = q.Trim('{', '}');
            foreach (NetAdapter a in list)
                if (string.Equals((a.Id ?? "").Trim('{', '}'), bare, StringComparison.OrdinalIgnoreCase)) return a;
            foreach (NetAdapter a in list)
                if (string.Equals(a.Name, q, StringComparison.OrdinalIgnoreCase)) return a;
            foreach (NetAdapter a in list)
                if (string.Equals(a.Description, q, StringComparison.OrdinalIgnoreCase)) return a;
            NetAdapter found = null;
            foreach (NetAdapter a in list)
            {
                if ((a.Name ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (found != null) return null;   // ambiguous
                found = a;
            }
            return found;
        }

        public static NetAdapter Find(string query)
        {
            return string.IsNullOrEmpty(query) ? null : Match(List(), query);
        }
    }
}
