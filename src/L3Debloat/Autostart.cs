// L3 Debloat by soybean_alien
// GPL-3.0 License
using System.Security;
using System.Security.Principal;

namespace L3Debloat;

/// <summary>Starts the app when this user signs in. Windows doesn't start administrator programs from its normal startup list,
/// so this is a scheduled task with highest rights.</summary>
public static class Autostart
{
    const string TaskName = "L3 Debloat";
    public const string TrayArgument = "--tray", OnArgument = "--autostart-on";

    /// <summary>Only for an installed copy: the task has administrator rights, so other programs must not be able to replace its file.</summary>
    public static bool Available { get; } = Environment.IsPrivilegedProcess && IsInstalled(AppContext.BaseDirectory);

    public static bool IsInstalled(string folder) =>
        folder.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    public static bool IsOn
    {
        get
        {
            try { return Folder().GetTask(TaskName).Enabled; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
        }
        set
        {
            if (value) Folder().RegisterTask(TaskName, Xml(Environment.ProcessPath!, WindowsIdentity.GetCurrent().User!.Value), 6, null, null, 3, null); // create or replace; as the signed-in user
            else if (IsOn) Folder().DeleteTask(TaskName, 0);
        }
    }

    static dynamic Folder()
    {
        dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", throwOnError: true)!)!;
        service.Connect();
        return service.GetFolder("\\");
    }

    /// <summary>Without these settings Windows would stop the app after three days, and not start it on battery.</summary>
    public static string Xml(string program, string user) => $"""
        <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <RegistrationInfo><Description>Starts L3 Debloat in the tray at sign-in.</Description></RegistrationInfo>
          <Triggers><LogonTrigger><UserId>{user}</UserId></LogonTrigger></Triggers>
          <Principals><Principal id="Author"><UserId>{user}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
          <Settings>
            <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
            <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
            <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
            <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
            <Priority>5</Priority>
          </Settings>
          <Actions Context="Author"><Exec><Command>{SecurityElement.Escape(program)}</Command><Arguments>{TrayArgument}</Arguments></Exec></Actions>
        </Task>
        """;
}
