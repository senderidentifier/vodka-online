using System.Drawing;
using System.Windows.Forms;

namespace VodkaSessionLauncher.Services;

public sealed class NotificationService
{
    private readonly NotifyIcon _notifyIcon = new()
    {
        Visible = true,
        Icon = SystemIcons.Application
    };

    public void Notify(string message)
    {
        _notifyIcon.BalloonTipTitle = "Vodka Session Launcher";
        _notifyIcon.BalloonTipText = message;
        _notifyIcon.ShowBalloonTip(3000);
    }
}
