using System;
using Avalonia.Controls;
using Desktop.ViewModels;
using System.Diagnostics;

namespace Desktop.Views;

public partial class MainWindow : Window
{
    private bool _allowClose;
    private bool _closeInProgress;

    public MainWindow()
    {
        InitializeComponent();

        Closing += HandleClosing;
    }

    private async void HandleClosing(
        object? sender,
        WindowClosingEventArgs e)
    {
        if (_allowClose)
        {
            return;
        }

        e.Cancel = true;

        if (_closeInProgress)
        {
            return;
        }

        _closeInProgress = true;

        try
        {
            if (DataContext is MainViewModel viewModel)
            {
                await viewModel.PrepareForShutdownAsync();
            }

            _allowClose = true;

            Close();
        }
        catch (Exception exception)
        {
            Trace.TraceError(
                $"Application shutdown persistence failed: {exception}");

            _closeInProgress = false;

            if (DataContext is MainViewModel viewModel)
            {
                viewModel.ReportShutdownFailure(exception);
            }
        }
    }
}
