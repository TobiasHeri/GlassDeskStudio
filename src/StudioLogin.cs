using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GlassDesk
{
    // Only the owner of this Run entry may remove it. Never change StartupApproved.
    internal static class StudioLogin
    {
        const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Name="GlassDesk Studio";
        internal static string Command(string exe) { return "\""+exe+"\" --startup"; }
        internal static bool Owns(string command,string exe) {
            return string.Equals(command,Command(exe),StringComparison.OrdinalIgnoreCase);
        }
        internal static void Set(bool enable) {
            string exe=Application.ExecutablePath;
            using(var key=enable?Registry.CurrentUser.CreateSubKey(Run):Registry.CurrentUser.OpenSubKey(Run,true)) {
                if(key==null) return;
                string old=key.GetValue(Name) as string;
                if(enable && !Owns(old,exe)) key.SetValue(Name,Command(exe),RegistryValueKind.String);
                else if(!enable && Owns(old,exe)) key.DeleteValue(Name,false);
            }
        }
    }
}
