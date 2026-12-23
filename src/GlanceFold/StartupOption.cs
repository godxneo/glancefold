using System;
using System.IO;
using Microsoft.Win32;
using System.Windows.Forms;

namespace GlanceFold;

// User-controlled sign-in setting. Nothing is registered during normal launch.
internal sealed class StartupOption
{
    const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName="GlanceFold";
    readonly Func<string> read;
    readonly Action<string> write;
    readonly string command;
    string original;
    internal string Error {get; private set;}
    internal bool Enabled=>original!=null && string.Equals(original,command,StringComparison.OrdinalIgnoreCase);
    internal bool OtherCopy=>original!=null && !Enabled && Error==null;
    internal static StartupOption Current()=>new StartupOption(Application.ExecutablePath,Read,Write);

    static string Read()
    {
        using var key=Registry.CurrentUser.OpenSubKey(Run,false);
        object value=key?.GetValue(ValueName,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
        if(value==null)return null;
        if(key.GetValueKind(ValueName)!=RegistryValueKind.String || !(value is string text))
            throw new InvalidDataException(W.Get("startupConflict"));
        return text;
    }
    static void Write(string command)
    {
        using var key=Registry.CurrentUser.CreateSubKey(Run,true);
        if(key==null)throw new UnauthorizedAccessException();
        if(command==null)key.DeleteValue(ValueName,false);
        else key.SetValue(ValueName,command,RegistryValueKind.String);
    }

    internal StartupOption(string executable,Func<string> read,Action<string> write)
    {
        command="\""+executable+"\"";
        this.read=read;this.write=write;
        try
        {
            original=read();
            if(original!=null && !Enabled)
            {
                string path=original.Trim('"');
                if(original!="\""+path+"\"" || path.Contains("\"") || !Path.IsPathRooted(path)
                    || !string.Equals(Path.GetFileName(path),"GlanceFold.exe",StringComparison.OrdinalIgnoreCase))
                    Error=W.Get("startupConflict");
            }
        }
        catch(Exception ex) when(SettingError(ex)){Error=ex.Message;}
    }
    static bool SettingError(Exception ex)=>Scanner.IsFileError(ex)||ex is ArgumentException||ex is InvalidOperationException;
    // Returns a message for the dialog on failure, leaving the other preferences editable.
    internal string Apply(bool enable)
    {
        if(enable==Enabled)return null;
        if(Error!=null)return Error;
        if(enable && command.Length>260)return W.Get("startupLong");
        try
        {
            if(read()!=original)return W.Get("startupConflict");
            string desired=enable?command:null;
            write(desired);
            if(read()!=desired)return W.Get("startupConflict");
            original=desired;
            return null;
        }
        catch(Exception ex) when(SettingError(ex)){return ex.Message;}
    }
}
