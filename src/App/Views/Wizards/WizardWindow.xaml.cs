using System.Windows;
using Otools.Net.StartAsAdmin.App.ViewModels.Wizards;

namespace Otools.Net.StartAsAdmin.App.Views.Wizards;

/// <summary>Modal host for any <see cref="WizardViewModel"/>.</summary>
public partial class WizardWindow
{
    private readonly WizardViewModel _wizard;
    private readonly Func<Task> _start;

    public WizardWindow(WizardViewModel wizard, Func<Task> start)
    {
        _wizard = wizard;
        _start = start;
        DataContext = wizard;
        InitializeComponent();
        wizard.CloseRequested += OnCloseRequested;
        Loaded += OnLoaded;
        Closed += (_, _) => wizard.CloseRequested -= OnCloseRequested;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) => await _start();

    private void OnCloseRequested(object? sender, bool completed)
    {
        _wizard.CloseRequested -= OnCloseRequested;
        DialogResult = completed;
    }
}
