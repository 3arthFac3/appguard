using System;
using System.Collections.Generic;
using System.IO;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.Serialization;
using AppGuard.Core;

namespace AppGuard.Service
{
    // Информация за компютъра, която се показва в конзолата.
    [DataContract]
    internal class DeviceInventory
    {
        [DataMember] public string OsName;
        [DataMember] public string OsBuild;
        [DataMember] public string Manufacturer;
        [DataMember] public string Model;
        [DataMember] public string SerialNumber;
        [DataMember] public string Cpu;
        [DataMember] public double RamGB;
        [DataMember] public double DiskTotalGB;
        [DataMember] public double DiskFreeGB;
        [DataMember] public string LocalIp;
        [DataMember] public string MacAddress;
        [DataMember] public string LastBoot;
        [DataMember] public string[] Users;        // влезлите потребители
        [DataMember] public string ActiveUser;     // този, който е на екрана
        [DataMember] public int AgentsConnected;
    }

    internal static class Inventory
    {
        private static DeviceInventory staticPart;
        private static DateTime staticAt = DateTime.MinValue;

        public static DeviceInventory Collect(int agentsConnected)
        {
            if (staticPart == null || (DateTime.UtcNow - staticAt).TotalHours > 6)
            {
                staticPart = CollectStatic();
                staticAt = DateTime.UtcNow;
            }
            DeviceInventory inv = new DeviceInventory();
            inv.OsName = staticPart.OsName; inv.OsBuild = staticPart.OsBuild;
            inv.Manufacturer = staticPart.Manufacturer; inv.Model = staticPart.Model; inv.SerialNumber = staticPart.SerialNumber;
            inv.Cpu = staticPart.Cpu; inv.RamGB = staticPart.RamGB; inv.LastBoot = staticPart.LastBoot;

            try
            {
                DriveInfo c = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
                inv.DiskTotalGB = Math.Round(c.TotalSize / 1073741824.0, 1);
                inv.DiskFreeGB = Math.Round(c.AvailableFreeSpace / 1073741824.0, 1);
            }
            catch { }

            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    IPInterfaceProperties props = ni.GetIPProperties();
                    if (props.GatewayAddresses.Count == 0) continue; // само интерфейса с изход навън
                    foreach (UnicastIPAddressInformation a in props.UnicastAddresses)
                        if (a.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            inv.LocalIp = a.Address.ToString();
                            inv.MacAddress = BitConverter.ToString(ni.GetPhysicalAddress().GetAddressBytes());
                            break;
                        }
                    if (inv.LocalIp != null) break;
                }
            }
            catch { }

            List<string> users = new List<string>();
            try
            {
                foreach (UserSession s in SessionTools.List())
                {
                    users.Add(s.User);
                    if (s.Active) inv.ActiveUser = s.User;
                }
            }
            catch { }
            inv.Users = users.ToArray();
            inv.AgentsConnected = agentsConnected;
            return inv;
        }

        private static DeviceInventory CollectStatic()
        {
            DeviceInventory d = new DeviceInventory();
            try
            {
                foreach (ManagementObject o in new ManagementObjectSearcher("SELECT Caption, BuildNumber, LastBootUpTime FROM Win32_OperatingSystem").Get())
                {
                    d.OsName = Convert.ToString(o["Caption"]);
                    d.OsBuild = Convert.ToString(o["BuildNumber"]);
                    try { d.LastBoot = ManagementDateTimeConverter.ToDateTime(Convert.ToString(o["LastBootUpTime"])).ToUniversalTime().ToString("o"); } catch { }
                }
                foreach (ManagementObject o in new ManagementObjectSearcher("SELECT Manufacturer, Model, TotalPhysicalMemory FROM Win32_ComputerSystem").Get())
                {
                    d.Manufacturer = Convert.ToString(o["Manufacturer"]);
                    d.Model = Convert.ToString(o["Model"]);
                    d.RamGB = Math.Round(Convert.ToDouble(o["TotalPhysicalMemory"]) / 1073741824.0, 1);
                }
                foreach (ManagementObject o in new ManagementObjectSearcher("SELECT Name FROM Win32_Processor").Get())
                {
                    d.Cpu = Convert.ToString(o["Name"]).Trim();
                    break;
                }
                foreach (ManagementObject o in new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BIOS").Get())
                    d.SerialNumber = Convert.ToString(o["SerialNumber"]).Trim();
            }
            catch (Exception ex) { Log.Error("Inventory: " + ex.Message); }
            return d;
        }
    }
}
