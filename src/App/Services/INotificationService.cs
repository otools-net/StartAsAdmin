namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Short, non-blocking messages (snackbars).</summary>
public interface INotificationService
{
    void ShowSuccess(string title, string message);

    void ShowError(string title, string message);
}
