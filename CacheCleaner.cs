using System;
using System.Diagnostics;
using System.IO;

namespace Spoofer
{
    /// <summary>
    /// Кэш-клинеры и функции очистки системы, перенесённые из cleaner.cs
    /// оригинального проекта SecHex-Spoofy.
    /// </summary>
    public static class CacheCleaner
    {
        public delegate void LogDelegate(string message, bool success);
        public static LogDelegate OnLog;

        private static void WriteLog(string message, bool success = true)
        {
            OnLog?.Invoke(message, success);
        }

        // Запуск консольной команды скрыто
        private static void RunCommand(string command, string arguments)
        {
            var psi = new ProcessStartInfo(command, arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = new Process { StartInfo = psi };
            process.Start();
            process.WaitForExit();
        }

        public static void FlushDnsCache()
        {
            try
            {
                RunCommand("ipconfig", "/flushdns");
                WriteLog("DNS-кэш очищен.");
            }
            catch (Exception ex)
            {
                WriteLog("Ошибка очистки DNS: " + ex.Message, false);
            }
        }

        public static void ClearWindowsLogs()
        {
            try
            {
                RunCommand("wevtutil", "el");
                WriteLog("Журналы Windows очищены.");
            }
            catch (Exception ex)
            {
                WriteLog("Ошибка очистки журналов: " + ex.Message, false);
            }
        }

        public static void ClearTemporaryCache()
        {
            try
            {
                var tempDir = new DirectoryInfo(Path.GetTempPath());
                var threshold = DateTime.Now.AddDays(-7);

                foreach (var file in tempDir.GetFiles())
                {
                    if (file.LastWriteTime < threshold)
                        file.Delete();
                }
                foreach (var dir in tempDir.GetDirectories())
                {
                    try { dir.Delete(true); } catch { }
                }

                WriteLog("Временный кэш очищен.");
            }
            catch (Exception ex)
            {
                WriteLog("Ошибка очистки кэша: " + ex.Message, false);
            }
        }

        public static void ClearWindowsTemp()
        {
            try
            {
                var tempDir = new DirectoryInfo(Path.GetTempPath());
                foreach (var file in tempDir.GetFiles())
                {
                    try { file.Delete(); } catch { }
                }
                foreach (var dir in tempDir.GetDirectories())
                {
                    try { dir.Delete(true); } catch { }
                }

                WriteLog("Папка Temp очищена.");
            }
            catch (Exception ex)
            {
                WriteLog("Ошибка очистки Temp: " + ex.Message, false);
            }
        }

        public static void TcpIpReset()
        {
            try
            {
                RunCommand("netsh", "int ip reset");
                WriteLog("TCP/IP сброшен.");
            }
            catch (Exception ex)
            {
                WriteLog("Ошибка сброса TCP/IP: " + ex.Message, false);
            }
        }

        public static void ClearChromeCookies()
        {
            try
            {
                string path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Google\\Chrome\\User Data\\Default\\Cookies");
                if (File.Exists(path))
                {
                    File.Delete(path);
                    WriteLog("Куки Chrome удалены.");
                }
                else
                {
                    WriteLog("Куки Chrome не найдены.");
                }
            }
            catch (Exception ex)
            {
                WriteLog("Ошибка удаления куки Chrome: " + ex.Message, false);
            }
        }

        public static void ClearFirefoxCookies()
        {
            try
            {
                string profiles = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Mozilla\\Firefox\\Profiles");
                if (Directory.Exists(profiles))
                {
                    var folders = Directory.GetDirectories(profiles);
                    if (folders.Length > 0)
                    {
                        string cookies = Path.Combine(folders[0], "cookies.sqlite");
                        if (File.Exists(cookies))
                        {
                            File.Delete(cookies);
                            WriteLog("Куки Firefox удалены.");
                        }
                        else
                        {
                            WriteLog("Куки Firefox не найдены.");
                        }
                    }
                    else
                    {
                        WriteLog("Профили Firefox не найдены.");
                    }
                }
            }
            catch (Exception ex)
            {
                WriteLog("Ошибка удаления куки Firefox: " + ex.Message, false);
            }
        }

        // SecHex Cleaner — полный сброс сети (аналог rstreset из cleaner.cs)
        public static void SecHexCleaner()
        {
            try
            {
                RunCommand("reg", "add \"HKLM\\System\\CurrentControlSet\\Services\\BFE\" /v \"Start\" /t REG_DWORD /d \"2\" /f");
                RunCommand("reg", "add \"HKLM\\System\\CurrentControlSet\\Services\\Dnscache\" /v \"Start\" /t REG_DWORD /d \"2\" /f");
                RunCommand("reg", "add \"HKLM\\System\\CurrentControlSet\\Services\\MpsSvc\" /v \"Start\" /t REG_DWORD /d \"2\" /f");
                RunCommand("reg", "add \"HKLM\\System\\CurrentControlSet\\Services\\WinHttpAutoProxySvc\" /v \"Start\" /t REG_DWORD /d \"3\" /f");
                RunCommand("sc", "config Dhcp start= auto");
                RunCommand("sc", "config DPS start= auto");
                RunCommand("sc", "config lmhosts start= auto");
                RunCommand("sc", "config NlaSvc start= auto");
                RunCommand("sc", "config nsi start= auto");
                RunCommand("sc", "config RmSvc start= auto");
                RunCommand("sc", "config Wcmsvc start= auto");
                RunCommand("sc", "config WdiServiceHost start= demand");
                RunCommand("sc", "config Winmgmt start= auto");
                RunCommand("sc", "config NcbService start= demand");
                RunCommand("sc", "config Netman start= demand");
                RunCommand("sc", "config netprofm start= demand");
                RunCommand("sc", "config WlanSvc start= auto");
                RunCommand("sc", "config WwanSvc start= demand");
                RunCommand("net", "start Dhcp");
                RunCommand("net", "start DPS");
                RunCommand("net", "start NlaSvc");
                RunCommand("net", "start nsi");
                RunCommand("net", "start RmSvc");
                RunCommand("net", "start Wcmsvc");

                // Сброс сетевых адаптеров (индексы 0-5)
                for (int i = 0; i < 6; i++)
                {
                    RunCommand("cmd", $"/c wmic path win32_networkadapter where index={i} call disable");
                }

                System.Threading.Thread.Sleep(6000);

                for (int i = 0; i < 6; i++)
                {
                    RunCommand("cmd", $"/c wmic path win32_networkadapter where index={i} call enable");
                }

                RunCommand("arp", "-d *");
                RunCommand("route", "-f");
                RunCommand("nbtstat", "-R");
                RunCommand("nbtstat", "-RR");
                RunCommand("netsh", "advfirewall reset");
                RunCommand("netcfg", "-d");
                RunCommand("netsh", "winsock reset");
                RunCommand("netsh", "int 6to4 reset all");
                RunCommand("netsh", "int httpstunnel reset all");
                RunCommand("netsh", "int ip reset");
                RunCommand("netsh", "int isatap reset all");
                RunCommand("netsh", "int portproxy reset all");
                RunCommand("netsh", "int tcp reset all");
                RunCommand("netsh", "int teredo reset all");
                RunCommand("ipconfig", "/release");
                RunCommand("ipconfig", "/flushdns");
                RunCommand("ipconfig", "/flushdns");
                RunCommand("ipconfig", "/flushdns");
                RunCommand("ipconfig", "/renew");

                WriteLog("SecHex Cleaner выполнен: сеть сброшена.");
            }
            catch (Exception ex)
            {
                WriteLog("Ошибка SecHex Cleaner: " + ex.Message, false);
            }
        }
    }
}
