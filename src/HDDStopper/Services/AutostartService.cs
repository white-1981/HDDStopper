using System;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.Messaging;

using Microsoft.Extensions.Logging;

using HDDStopper.Models.Configuration;
using HDDStopper.Models.Constants;
using HDDStopper.ViewModels.Automation;
using HDDStopper.ViewModels.Messages;

namespace HDDStopper.Services;

/// <summary>
/// Автозапуск через задачу Планировщика (вход в систему, наивысшие права): запись в Run для приложения
/// с <c>requireAdministrator</c> Windows при входе молча пропускает.
/// </summary>
public class AutostartService(
    ILogger<AutostartService> logger,
    IMessenger messenger,
    Config config,
    AutomationViewModel automationViewModel) : IRecipient<AutostartChangedMessage>, IDisposable
{
    public void Receive(AutostartChangedMessage message)
    {
        config.IsAutostart = message.IsEnabled;
        Run(message.IsEnabled ? Register : Unregister);
    }

    public void Dispose() => messenger.UnregisterAll(this);

    internal void Start()
    {
        // Значение ставим до подписки, чтобы не получить собственное сообщение
        automationViewModel.IsAutostartEnabled = config.IsAutostart;
        messenger.RegisterAll(this);

        // Пересоздаём задачу, чтобы путь к exe был актуальным
        if (config.IsAutostart) Run(Register);
    }

    // Fire-and-forget: schtasks медленный, исключения только в лог
    private void Run(Action action) => Task.Run(() =>
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ошибка при настройке автозапуска: {e:l}", ex.Message);
        }
    });

    private void Register()
    {
        var exe = Process.GetCurrentProcess().MainModule!.FileName;
        var user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
        var xml = $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <Triggers>
                <LogonTrigger><Enabled>true</Enabled><UserId>{user}</UserId></LogonTrigger>
              </Triggers>
              <Principals>
                <Principal id="Author">
                  <UserId>{user}</UserId>
                  <LogonType>InteractiveToken</LogonType>
                  <RunLevel>HighestAvailable</RunLevel>
                </Principal>
              </Principals>
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <Enabled>true</Enabled>
              </Settings>
              <Actions Context="Author">
                <Exec>
                  <Command>{SecurityElement.Escape(exe)}</Command>
                  <Arguments>{AppConstants.TrayArgument}</Arguments>
                  <WorkingDirectory>{SecurityElement.Escape(Path.GetDirectoryName(exe))}</WorkingDirectory>
                </Exec>
              </Actions>
            </Task>
            """;

        var file = Path.Combine(Path.GetTempPath(), $"{AppConstants.Name}-{Guid.NewGuid():N}.xml");
        try
        {
            File.WriteAllText(file, xml, Encoding.Unicode);
            Schtasks($"/Create /TN \"{AppConstants.Name}\" /XML \"{file}\" /F");
        }
        finally
        {
            File.Delete(file);
        }
        logger.LogInformation("Автозапуск включён");
    }

    private void Unregister()
    {
        Schtasks($"/Delete /TN \"{AppConstants.Name}\" /F");
        logger.LogInformation("Автозапуск выключен");
    }

    private void Schtasks(string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo("schtasks.exe", arguments)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        })!;
        var error = process.StandardError.ReadToEnd();
        if (!process.WaitForExit(15000))
        {
            process.Kill();
            throw new TimeoutException("schtasks не ответил за 15 секунд");
        }
        if (process.ExitCode != 0)
            logger.LogWarning("schtasks {a:l} завершился с кодом {c}: {e:l}", arguments, process.ExitCode, error.Trim());
    }
}
