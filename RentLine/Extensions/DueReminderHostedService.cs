using RentLine.Helpers;
using RentLine.Services.Interfaces;

namespace RentLine.Extensions;

public sealed class DueReminderHostedService : BackgroundService
{
    private readonly IDueReminderService _reminders;

    public DueReminderHostedService(IDueReminderService reminders)
    {
        _reminders = reminders;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            SendReminders();
            await Task.Delay(TimeSpan.FromHours(DueReminderLimits.CheckEveryHours), stoppingToken);
        }
    }

    private void SendReminders()
    {
        try
        {
            _reminders.SendDueReminders();
        }
        catch (Exception)
        {
            Console.WriteLine("Due payment reminders could not be sent.");
        }
    }
}
