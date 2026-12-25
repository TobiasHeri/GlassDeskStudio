using System;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;

namespace GlassDesk
{
    // Interactive user only. Never store a password or change global startup policy.
    internal static class StudioLogin
    {
        const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Name="GlassDesk Studio";
        internal static string Command(string exe) { return "\""+exe+"\" --startup"; }
        internal static bool Owns(string command,string exe) {
            return string.Equals(command,Command(exe),StringComparison.OrdinalIgnoreCase);
        }
        const string Description="GlassDesk Studio · Windows sign-in";
        static readonly object gate=new object();
        static int generation;

        internal static void EnsureAsync()
        {
            int request=Volatile.Read(ref generation);
            ThreadPool.QueueUserWorkItem(delegate {
                lock(gate) {
                    if(request!=generation) return;
                    App.Safe("login registration",delegate { Configure(true,false); });
                }
            });
        }
        internal static bool Set(bool enable)
        {
            Interlocked.Increment(ref generation);
            lock(gate) return Configure(enable,true);
        }

        static bool Configure(bool enable,bool explicitChange)
        {
            string exe=Application.ExecutablePath;
            bool task=false;
            try { task=Schedule(exe,enable,explicitChange); }
            catch(Exception ex) { Program.Log(new InvalidOperationException("Studio logon task unavailable",ex)); }
            // Keep the previous Run fallback until the logon task is verified.
            using(var key=enable && !task ? Registry.CurrentUser.CreateSubKey(Run) : Registry.CurrentUser.OpenSubKey(Run,true)) {
                if(key==null) return task;
                string old=key.GetValue(Name) as string;
                if(enable && !task) {
                    if(!Owns(old,exe)) key.SetValue(Name,Command(exe),RegistryValueKind.String);
                } else if(Owns(old,exe) || (enable && task && IsStudioRun(old))) key.DeleteValue(Name,false);
            }
            return task;
        }
        internal static bool IsStudioRun(string command)
        {
            return command!=null && command.StartsWith("\"") &&
                command.EndsWith("\\GlassDeskStudio.exe\" --startup",StringComparison.OrdinalIgnoreCase) &&
                command.IndexOf('"',1)==command.Length-"\" --startup".Length;
        }

        // Task Scheduler's own default (7) runs a program below everything else, with slow disk access. During the
        // rush after sign-in that alone held Studio back for many seconds. 4 is what a normal program gets.
        const int Priority=4;
        static bool Schedule(string exe,bool enable,bool explicitChange)
        {
            string sid;
            using(var user=WindowsIdentity.GetCurrent()) sid=user.User.Value;
            string name="GlassDesk Studio - "+sid;
            dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));
            service.Connect();
            dynamic folder=service.GetFolder("\\");
            dynamic old=null;
            try { old=folder.GetTask(name); }
            catch(System.IO.FileNotFoundException) { old=null; }
            catch(COMException e) { if(e.ErrorCode!=unchecked((int)0x80070002)) throw; }
            if(old!=null) {
                dynamic existing=old.Definition;
                if(existing.RegistrationInfo.Description!=Description || existing.Actions.Count!=1 ||
                   existing.Actions[1].Type!=0 || existing.Actions[1].Arguments!="--startup")
                    throw new InvalidOperationException("Unrelated sign-in task at Studio name");
                bool same=string.Equals((string)existing.Actions[1].Path,exe,StringComparison.OrdinalIgnoreCase);
                if(!enable) {
                    if(same || !System.IO.File.Exists((string)existing.Actions[1].Path)) folder.DeleteTask(name,0);
                    return false;
                }
                if(!old.Enabled && !explicitChange) return true;
                if(same && old.Enabled && existing.Settings.Priority==Priority) return true;
            }
            if(!enable) return false;

            dynamic definition=service.NewTask(0);
            definition.RegistrationInfo.Description=Description;
            definition.Principal.UserId=sid;
            definition.Principal.LogonType=3; // TASK_LOGON_INTERACTIVE_TOKEN
            definition.Principal.RunLevel=0;
            dynamic options=definition.Settings;
            options.DisallowStartIfOnBatteries=false;
            options.StopIfGoingOnBatteries=false;
            options.ExecutionTimeLimit="PT0S";
            options.MultipleInstances=2; // IgnoreNew
            options.Priority=Priority;
            dynamic trigger=definition.Triggers.Create(9); // TASK_TRIGGER_LOGON
            trigger.UserId=sid;
            dynamic action=definition.Actions.Create(0);
            action.Path=exe;
            action.Arguments="--startup";
            dynamic saved=folder.RegisterTaskDefinition(name,definition,old==null?2:4,sid,null,3,null);
            return saved.Enabled && string.Equals((string)saved.Definition.Actions[1].Path,exe,StringComparison.OrdinalIgnoreCase);
        }
    }
}
