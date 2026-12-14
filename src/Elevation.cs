using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;

namespace DshTray
{
    /// <summary>
    /// Elevation helpers. DSH inherits the tray's token, so "run DSH as
    /// administrator" is implemented by relaunching the tray elevated and then
    /// letting it spawn DSH. That also keeps stop/restart working, because an
    /// elevated tray can terminate an elevated child.
    /// </summary>
    internal static class Elevation
    {
        public static bool IsElevated
        {
            get
            {
                try
                {
                    using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                    {
                        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
                    }
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>Builds the command line used when relaunching into the other elevation level.</summary>
        public static string BuildRelaunchArguments(string dataDir, bool silent)
        {
            string arguments = "--data " + Util.Quote(dataDir) + " --relaunch";
            if (silent) arguments += " --silent";
            string instance = Environment.GetEnvironmentVariable("DSHTRAY_INSTANCE");
            if (!string.IsNullOrEmpty(instance)) arguments += " --instance " + Util.Quote(instance);
            return arguments;
        }

        /// <summary>Starts the exe elevated; the user sees a UAC prompt. False when it is declined.</summary>
        public static bool StartElevated(string exePath, string arguments)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exePath, arguments);
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                psi.WorkingDirectory = Path.GetDirectoryName(exePath);
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Starts the exe with the current (unelevated) user token. An elevated
        /// process cannot drop privileges itself, so the shell is asked to do it.
        /// </summary>
        public static bool StartNormal(string exePath, string arguments)
        {
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string explorer = Path.Combine(windows, "explorer.exe");
            try
            {
                if (File.Exists(explorer))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(explorer, Util.Quote(exePath) + " " + arguments);
                    psi.UseShellExecute = false;
                    psi.WorkingDirectory = Path.GetDirectoryName(exePath);
                    Process.Start(psi);
                    return true;
                }
            }
            catch
            {
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exePath, arguments);
                psi.UseShellExecute = true;
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}