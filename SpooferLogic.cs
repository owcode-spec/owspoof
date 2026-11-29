using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;

namespace Spoofer
{
    /// <summary>
    /// Логика спуфинга оборудования, перенесённая из оригинального проекта
    /// SecHex-Spoofy (Ninsa-xlr/UWUspoofer-HWIDspoofer).
    /// Все методы работают с реестром Windows и требуют прав администратора.
    /// </summary>
    public static class SpooferLogic
    {
        // === Вспомогательные генераторы ===

        private static string RandomId(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var result = new char[length];
            var random = new Random();
            for (int i = 0; i < length; i++)
                result[i] = chars[random.Next(chars.Length)];
            return new string(result);
        }

        private static string RandomIdprid(int length)
        {
            const string digits = "0123456789";
            const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var random = new Random();
            var id = new char[length];
            int dashIndex = 5;
            int letterIndex = 17;
            for (int i = 0; i < length; i++)
            {
                if (i == dashIndex)
                {
                    id[i] = '-';
                    dashIndex += 6;
                }
                else if (i == letterIndex)
                {
                    id[i] = letters[random.Next(letters.Length)];
                }
                else if (i == letterIndex + 1)
                {
                    id[i] = letters[random.Next(letters.Length)];
                }
                else
                {
                    id[i] = digits[random.Next(digits.Length)];
                }
            }
            return new string(id);
        }

        private static string RandomIdprid2(int length)
        {
            const string digits = "0123456789";
            const string letters = "abcdefghijklmnopqrstuvwxyz";
            var random = new Random();
            var id = new char[length];
            for (int i = 0; i < length; i++)
            {
                if (i == 8 || i == 13 || i == 18 || i == 23)
                    id[i] = '-';
                else if (i % 5 == 4)
                    id[i] = letters[random.Next(letters.Length)];
                else
                    id[i] = digits[random.Next(digits.Length)];
            }
            return new string(id);
        }

        private static string RandomMac()
        {
            const string chars = "ABCDEF0123456789";
            const string windows = "26AE";
            var random = new Random();
            var result = chars[random.Next(chars.Length)].ToString();
            result += windows[random.Next(windows.Length)];
            for (int i = 0; i < 5; i++)
            {
                result += "-";
                result += chars[random.Next(chars.Length)];
                result += chars[random.Next(chars.Length)];
            }
            return result;
        }

        private static readonly string[] DiskNames = new[]
        {
            "Samsung SSD 870 QVO 1TB", "NVMe KINGSTON SA2000M2105", "Crucial MX500 1TB",
            "WD Blue 2TB", "Seagate Barracuda 4TB", "Intel 660p 1TB", "SanDisk Ultra 3D 2TB",
            "Toshiba X300 6TB", "Adata XPG SX8200 Pro 1TB", "HP EX920 512GB", "Kingston A2000 500GB",
            "Corsair MP600 2TB", "Western Digital Black 6TB", "Crucial P1 1TB", "Seagate FireCuda 2TB",
            "Samsung 970 EVO Plus 1TB", "ADATA Swordfish 500GB", "Toshiba N300 8TB", "WD Red Pro 10TB",
            "Kingston KC600 256GB"
        };

        private static string GetRandomDiskName()
        {
            return DiskNames[new Random().Next(DiskNames.Length)];
        }

        private static void LocalAreaConection(string adapterId, bool enable = true)
        {
            string interfaceName = "Ethernet";
            foreach (NetworkInterface i in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (i.Id == adapterId)
                {
                    interfaceName = i.Name;
                    break;
                }
            }

            string control = enable ? "enable" : "disable";
            var psi = new ProcessStartInfo("netsh", $"interface set interface \"{interfaceName}\" {control}");
            var p = new Process { StartInfo = psi };
            p.Start();
            p.WaitForExit();
        }

        // === Логирование ===

        public delegate void LogDelegate(string tag, string before, string after, bool success);
        public static LogDelegate OnLog;

        private static void WriteLog(string tag, string before, string after, bool success = true)
        {
            OnLog?.Invoke(tag, before, after, success);
        }

        private static void CheckAdmin()
        {
            var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            if (!principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator))
            {
                throw new Exception("Запустите программу от имени администратора");
            }
        }

        // === Методы спуфинга ===

        public static void SpoofDisk()
        {
            try
            {
                CheckAdmin();
                using var scsiPorts = Registry.LocalMachine.OpenSubKey("HARDWARE\\DEVICEMAP\\Scsi");
                if (scsiPorts == null) throw new Exception("HARDWARE\\DEVICEMAP\\Scsi не найден");

                foreach (string port in scsiPorts.GetSubKeyNames())
                {
                    using var scsiBuses = Registry.LocalMachine.OpenSubKey($"HARDWARE\\DEVICEMAP\\Scsi\\{port}");
                    if (scsiBuses == null) continue;

                    foreach (string bus in scsiBuses.GetSubKeyNames())
                    {
                        using var scsiBus = Registry.LocalMachine.OpenSubKey(
                            $"HARDWARE\\DEVICEMAP\\Scsi\\{port}\\{bus}\\Target Id 0\\Logical Unit Id 0", true);
                        if (scsiBus == null) continue;

                        object deviceType = scsiBus.GetValue("DeviceType");
                        if (deviceType != null && deviceType.ToString() == "DiskPeripheral")
                        {
                            string identifierBefore = scsiBus.GetValue("Identifier")?.ToString() ?? "";
                            string serialBefore = scsiBus.GetValue("SerialNumber")?.ToString() ?? "";

                            string identifierAfter = GetRandomDiskName();
                            string serialAfter = RandomId(14);

                            scsiBus.SetValue("DeviceIdentifierPage", Encoding.UTF8.GetBytes(serialAfter));
                            scsiBus.SetValue("Identifier", identifierAfter);
                            scsiBus.SetValue("InquiryData", Encoding.UTF8.GetBytes(identifierAfter));
                            scsiBus.SetValue("SerialNumber", serialAfter);

                            WriteLog("disk", $"Identifier: {identifierBefore}, Serial: {serialBefore}",
                                $"Identifier: {identifierAfter}, Serial: {serialAfter}");
                        }
                    }
                }

                using var diskKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Enum\\IDE");
                if (diskKey != null)
                {
                    foreach (string controllerId in diskKey.GetSubKeyNames())
                    {
                        using var controller = diskKey.OpenSubKey(controllerId);
                        if (controller == null) continue;

                        foreach (string diskId in controller.GetSubKeyNames())
                        {
                            using var disk = controller.OpenSubKey(diskId, true);
                            if (disk == null) continue;

                            string serialBefore = disk.GetValue("SerialNumber")?.ToString() ?? "";
                            string serialAfter = RandomId(14);
                            disk.SetValue("SerialNumber", serialAfter);

                            WriteLog("disk", $"IDE Disk {diskId} Serial: {serialBefore}",
                                $"IDE Disk {diskId} Serial: {serialAfter}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа диска: " + ex.Message);
            }
        }

        public static void SpoofMac()
        {
            try
            {
                CheckAdmin();
                using var networkAdapters = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}");
                if (networkAdapters == null) throw new Exception("Класс сетевых адаптеров не найден");

                foreach (string adapter in networkAdapters.GetSubKeyNames())
                {
                    if (adapter == "Properties") continue;

                    using var networkAdapter = Registry.LocalMachine.OpenSubKey(
                        $"SYSTEM\\CurrentControlSet\\Control\\Class\\{{4d36e972-e325-11ce-bfc1-08002be10318}}\\{adapter}", true);
                    if (networkAdapter == null) continue;
                    if (networkAdapter.GetValue("BusType") == null) continue;

                    string adapterId = networkAdapter.GetValue("NetCfgInstanceId")?.ToString() ?? "";
                    string macBefore = networkAdapter.GetValue("NetworkAddress")?.ToString() ?? "(не задан)";
                    string macAfter = RandomMac();

                    networkAdapter.SetValue("NetworkAddress", macAfter);
                    LocalAreaConection(adapterId, false);
                    LocalAreaConection(adapterId, true);

                    WriteLog("mac", $"Adapter {adapterId} MAC: {macBefore}",
                        $"Adapter {adapterId} MAC: {macAfter}");
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа MAC: " + ex.Message);
            }
        }

        public static void SpoofGuid()
        {
            try
            {
                CheckAdmin();
                using var hwGuid = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\0001", true);
                if (hwGuid == null) throw new Exception("HwProfileGuid ключ не найден");

                string before = hwGuid.GetValue("HwProfileGuid")?.ToString() ?? "(не задан)";
                string after = Guid.NewGuid().ToString();
                hwGuid.DeleteValue("HwProfileGuid", false);
                hwGuid.SetValue("HwProfileGuid", after);

                WriteLog("guid", $"HwProfileGuid: {before}", $"HwProfileGuid: {after}");
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа GUID: " + ex.Message);
            }
        }

        public static void SpoofMachineId()
        {
            try
            {
                CheckAdmin();
                using var machineIdKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\SQMClient", true);
                if (machineIdKey == null) throw new Exception("SQMClient ключ не найден");

                string before = machineIdKey.GetValue("MachineId")?.ToString() ?? "(не задан)";
                string after = Guid.NewGuid().ToString();
                machineIdKey.DeleteValue("MachineId", false);
                machineIdKey.SetValue("MachineId", after);

                WriteLog("machineid", $"MachineId: {before}", $"MachineId: {after}");
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа MachineId: " + ex.Message);
            }
        }

        public static void SpoofBiosReleaseDate()
        {
            try
            {
                CheckAdmin();
                using var sysInfo = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\SystemInformation", true);
                if (sysInfo == null) throw new Exception("SystemInformation ключ не найден");

                string before = sysInfo.GetValue("BIOSReleaseDate")?.ToString() ?? "(не задан)";

                var rnd = new Random();
                string date = $"{rnd.Next(1, 13):D2}/{rnd.Next(1, 31):D2}/{rnd.Next(1990, 2023)}";
                sysInfo.SetValue("BIOSReleaseDate", date);

                WriteLog("bios", $"BIOSReleaseDate: {before}", $"BIOSReleaseDate: {date}");
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа BIOS: " + ex.Message);
            }
        }

        public static void SpoofMachineGuid()
        {
            try
            {
                CheckAdmin();
                using var cryptoKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Cryptography", true);
                if (cryptoKey == null) throw new Exception("Cryptography ключ не найден");

                string before = cryptoKey.GetValue("MachineGuid")?.ToString() ?? "(не задан)";
                string after = RandomIdprid2(32);
                cryptoKey.SetValue("MachineGuid", after);

                WriteLog("machineguid", $"MachineGuid: {before}", $"MachineGuid: {after}");
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа MachineGuid: " + ex.Message);
            }
        }

        public static void SpoofPcName()
        {
            try
            {
                CheckAdmin();
                string newName = "SecHex-" + RandomId(7);
                string originalName = "";

                using var cnKey = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ComputerName", true);
                if (cnKey == null) throw new Exception("ComputerName ключ не найден");

                originalName = cnKey.GetValue("ComputerName")?.ToString() ?? "";
                cnKey.SetValue("ComputerName", newName);
                cnKey.SetValue("ActiveComputerName", newName);
                cnKey.SetValue("ComputerNamePhysicalDnsDomain", "");

                using var acnKey = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ActiveComputerName", true);
                if (acnKey != null)
                {
                    acnKey.SetValue("ComputerName", newName);
                    acnKey.SetValue("ActiveComputerName", newName);
                    acnKey.SetValue("ComputerNamePhysicalDnsDomain", "");
                }

                using var hostKey = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters", true);
                if (hostKey != null)
                {
                    hostKey.SetValue("Hostname", newName);
                    hostKey.SetValue("NV Hostname", newName);
                }

                using var ifacesKey = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces", true);
                if (ifacesKey != null)
                {
                    foreach (string iface in ifacesKey.GetSubKeyNames())
                    {
                        using var ifaceKey = ifacesKey.OpenSubKey(iface, true);
                        if (ifaceKey != null)
                        {
                            ifaceKey.SetValue("Hostname", newName);
                            ifaceKey.SetValue("NV Hostname", newName);
                        }
                    }
                }

                WriteLog("pcname", $"ComputerName: {originalName}", $"ComputerName: {newName}");
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа имени ПК: " + ex.Message);
            }
        }

        public static void SpoofDisplay()
        {
            try
            {
                CheckAdmin();
                using var displaySettings = Registry.CurrentUser.OpenSubKey(
                    "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\RunMRU", true);
                if (displaySettings == null) throw new Exception("RunMRU ключ не найден");

                string before = displaySettings.GetValue("MRU0")?.ToString() ?? "(не задан)";
                int id = new Random().Next(1, 9);
                string spoofed = $"SpoofedDisplay{id}";

                for (int i = 0; i <= 4; i++)
                    displaySettings.SetValue($"MRU{i}", spoofed);

                WriteLog("display", $"Display ID: {before}", $"Display ID: {spoofed}");
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа дисплея: " + ex.Message);
            }
        }

        public static void SpoofEfi()
        {
            try
            {
                CheckAdmin();
                using var efi = Registry.LocalMachine.OpenSubKey(
                    "SYSTEM\\CurrentControlSet\\Control\\Nsi\\{eb004a03-9b1a-11d4-9123-0050047759bc}\\26", true);
                if (efi == null) throw new Exception("EFI ключ не найден");

                string before = efi.GetValue("VariableId")?.ToString() ?? "(не задан)";
                string after = Guid.NewGuid().ToString();
                efi.SetValue("VariableId", after);

                WriteLog("efi", $"EFI VariableId: {before}", $"EFI VariableId: {after}");
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа EFI: " + ex.Message);
            }
        }

        public static void SpoofSmBios()
        {
            try
            {
                CheckAdmin();
                using var smbios = Registry.LocalMachine.OpenSubKey(
                    "HARDWARE\\DESCRIPTION\\System\\BIOS", true);
                if (smbios == null) throw new Exception("SMBIOS BIOS ключ не найден");

                string before = smbios.GetValue("SystemSerialNumber")?.ToString() ?? "(не задан)";
                string after = RandomId(10);
                smbios.SetValue("SystemSerialNumber", after);

                WriteLog("smbios", $"SystemSerialNumber: {before}", $"SystemSerialNumber: {after}");
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа SMBIOS: " + ex.Message);
            }
        }

        public static void SpoofProductId()
        {
            try
            {
                CheckAdmin();
                using var productKey = Registry.LocalMachine.OpenSubKey(
                    "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", true);
                if (productKey == null) throw new Exception("Windows NT CurrentVersion ключ не найден");

                string before = productKey.GetValue("ProductId")?.ToString() ?? "(не задан)";
                string after = RandomIdprid(20);
                productKey.SetValue("ProductId", after);

                WriteLog("product", $"ProductId: {before}", $"ProductId: {after}");
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа Product ID: " + ex.Message);
            }
        }

        public static void SpoofInstallationId()
        {
            try
            {
                CheckAdmin();
                using var key = Registry.LocalMachine.OpenSubKey(
                    "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", true);
                if (key == null) throw new Exception("Windows NT CurrentVersion ключ не найден");

                string before = key.GetValue("InstallationID")?.ToString() ?? "(не задан)";
                string after = Guid.NewGuid().ToString();
                key.SetValue("InstallationID", after);

                WriteLog("installationid", $"InstallationID: {before}", $"InstallationID: {after}");
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа Installation ID: " + ex.Message);
            }
        }

        private static string GenerateGpuDeviceId()
        {
            const string hex = "0123456789ABCDEF";
            var random = new Random();

            string dev = "";
            for (int i = 0; i < 4; i++)
                dev += hex[random.Next(hex.Length)];

            string subsys = "";
            for (int i = 0; i < 8; i++)
                subsys += hex[random.Next(hex.Length)];

            return $"PCI\\VEN_10DE&DEV_{dev}&SUBSYS_{subsys}&REV_A1";
        }

        public static void SpoofGPU()
        {
            try
            {
                CheckAdmin();

                using var gpuClass = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}", true);
                if (gpuClass == null) throw new Exception("Класс видеокарт не найден");

                foreach (string subkey in gpuClass.GetSubKeyNames())
                {
                    using var device = gpuClass.OpenSubKey(subkey, true);
                    if (device == null) continue;

                    string driverDesc = device.GetValue("DriverDesc")?.ToString() ?? "";
                    if (string.IsNullOrEmpty(driverDesc)) continue;

                    string deviceIdBefore = device.GetValue("DeviceID")?.ToString() ?? "(не задан)";
                    string hardwareIdBefore = device.GetValue("HardwareID")?.ToString() ?? "(не задан)";

                    string newDeviceId = GenerateGpuDeviceId();

                    device.SetValue("DeviceID", newDeviceId);

                    if (device.GetValue("HardwareID") != null)
                    {
                        device.SetValue("HardwareID", new string[] { newDeviceId });
                    }

                    WriteLog("gpu", $"DriverDesc: {driverDesc}, DeviceID: {deviceIdBefore}, HardwareID: {hardwareIdBefore}",
                        $"DriverDesc: {driverDesc}, DeviceID: {newDeviceId}, HardwareID: {newDeviceId}");
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка спуфа GPU: " + ex.Message);
            }
        }

        /// <summary>
        /// Проверка наличия необходимых разделов реестра.
        /// </summary>
        public static bool CheckRegistryEntries(out string missing)
        {
            var entries = new[]
            {
                "HARDWARE\\DEVICEMAP\\Scsi",
                "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ComputerName",
                "SYSTEM\\CurrentControlSet\\Control\\ComputerName\\ActiveComputerName",
                "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters",
                "SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces",
                "SYSTEM\\CurrentControlSet\\Control\\IDConfigDB\\Hardware Profiles\\0001",
                "SOFTWARE\\Microsoft\\Cryptography",
                "SOFTWARE\\Microsoft\\SQMClient",
                "SYSTEM\\CurrentControlSet\\Control\\SystemInformation",
                "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}",
                "SYSTEM\\CurrentControlSet\\Control\\Nsi\\{eb004a03-9b1a-11d4-9123-0050047759bc}\\26",
                "HARDWARE\\DESCRIPTION\\System\\BIOS"
            };

            var missingList = new List<string>();
            foreach (var entry in entries)
            {
                using var key = Registry.LocalMachine.OpenSubKey(entry);
                if (key == null)
                    missingList.Add(entry);
            }

            missing = string.Join(Environment.NewLine, missingList);
            return missingList.Count == 0;
        }
    }
}
