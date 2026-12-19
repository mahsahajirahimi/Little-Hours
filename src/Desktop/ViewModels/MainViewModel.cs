using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using LittleHours.Application.DTOs.Focus;
using LittleHours.Application.UseCases.Focus;

namespace Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly FocusSessionManagementUseCase _focusSessions;

    private Task? _initializationTask;

    [ObservableProperty]
    public partial string Greeting { get; set; } =
        "Loading Little Hours...";

    [ObservableProperty]
    public partial string StatusMessage { get; set; } =
        "Initializing local database...";

    [ObservableProperty]
    public partial FocusSessionDto? CurrentSession { get; set; }

    public MainViewModel(
        FocusSessionManagementUseCase focusSessions)
    {
        _focusSessions = focusSessions;
    }

    public Task InitializeAsync(Func<Task>? prepareStorage = null)
    {
        _initializationTask ??= InitializeCoreAsync(prepareStorage);

        return _initializationTask;
    }

    private async Task InitializeCoreAsync(Func<Task>? prepareStorage)
    {
        if (prepareStorage is not null)
        {
            await prepareStorage();
        }

        CurrentSession =
            await _focusSessions.RecoverActiveSessionAsync();

        if (CurrentSession is null)
        {
            Greeting = "Welcome to Little Hours!";
            StatusMessage = "No unfinished focus session.";

            return;
        }

        Greeting = CurrentSession.Activity;
        StatusMessage =
            $"Previous session restored: {CurrentSession.Status}.";
    }

    public async Task<FocusSessionDto> StartFocusAsync(
        string activity,
        int durationMinutes,
        CancellationToken cancellationToken = default)
    {
        CurrentSession = await _focusSessions.StartAsync(
            activity,
            durationMinutes,
            cancellationToken);

        Greeting = CurrentSession.Activity;
        StatusMessage = "Focus session running.";

        return CurrentSession;
    }

    public async Task<FocusSessionDto> PauseFocusAsync(
        CancellationToken cancellationToken = default)
    {
        var sessionId = CurrentSession?.Id
            ?? throw new InvalidOperationException(
                "There is no current focus session.");

        CurrentSession = await _focusSessions.PauseAsync(
            sessionId,
            cancellationToken);

        StatusMessage = "Focus session paused.";

        return CurrentSession;
    }

    public async Task<FocusSessionDto> ResumeFocusAsync(
        CancellationToken cancellationToken = default)
    {
        var sessionId = CurrentSession?.Id
            ?? throw new InvalidOperationException(
                "There is no current focus session.");

        CurrentSession = await _focusSessions.ResumeAsync(
            sessionId,
            cancellationToken);

        StatusMessage = "Focus session resumed.";

        return CurrentSession;
    }

    public async Task PrepareForShutdownAsync(
        CancellationToken cancellationToken = default)
    {
        if (_initializationTask is not null)
        {
            try
            {
                await _initializationTask;
            }
            catch
            {
                return;
            }
        }

        CurrentSession = await _focusSessions.PauseActiveSessionAsync(
            cancellationToken);

        StatusMessage = CurrentSession is null
            ? "No active focus session to save."
            : "Focus session saved as paused.";
    }

    public void ReportInitializationFailure(Exception exception)
    {
        Greeting = "Little Hours could not initialize.";
        StatusMessage = exception.Message;
    }

    public void ReportShutdownFailure(Exception exception)
    {
        StatusMessage =
            $"Could not save the focus session: {exception.Message}";
    }
}
