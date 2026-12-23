using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LittleHours.Application.DTOs.Focus;
using LittleHours.Application.DTOs.Companion;
using LittleHours.Application.UseCases.Companion;
using LittleHours.Domain.Enums.Companion;
using LittleHours.Application.UseCases.Focus;
using LittleHours.Application.UseCases.Rewards;
using LittleHours.Domain.Enums.Focus;

namespace Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly FocusSessionManagementUseCase _focusSessions;
    private readonly GetRewardBalanceUseCase _getRewardBalance;
    private readonly CompanionProfileManagementUseCase _companionProfiles;
    private readonly DispatcherTimer _refreshTimer;
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private Task? _initializationTask;

    [ObservableProperty]
    public partial string Greeting { get; set; } = "Loading Little Hours...";

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = "Initializing local database...";

    [ObservableProperty]
    public partial FocusSessionDto? CurrentSession { get; set; }

    [ObservableProperty]
    public partial string ActivityInput { get; set; } = "Study";

    [ObservableProperty]
    public partial string DurationMinutesInput { get; set; } = "25";

    [ObservableProperty]
    public partial string TimerText { get; set; } = "25:00";

    [ObservableProperty]
    public partial string SessionPhase { get; set; } = "Ready to focus";

    [ObservableProperty]
    public partial bool IsReady { get; set; }

    [ObservableProperty]
    public partial CompanionProfileDto? CurrentCompanion { get; set; }

    public CompanionState CurrentCompanionState =>
        CompanionStateResolver.Resolve(CurrentSession?.Status);

    public string CompanionDisplayName =>
        CurrentCompanion?.Name ?? "Companion";

    [ObservableProperty]
    public partial string CompanionNameInput { get; set; } = "";

    [ObservableProperty]
    public partial string CompanionFeedback { get; set; } = "";

    public string CompanionMoodText => CurrentCompanionState switch
    {
        CompanionState.Focusing => "Let's focus together.",
        CompanionState.Resting => "Taking a little break.",
        CompanionState.Celebrating => "We did it!",
        _ => "Ready when you are!"
    };

    public string CompanionEyes => CurrentCompanionState switch
    {
        CompanionState.Resting => "—   —",
        CompanionState.Celebrating => "^   ^",
        _ => "•   •"
    };

    public string CompanionAccessory => CurrentCompanionState switch
    {
        CompanionState.Focusing => "📖",
        CompanionState.Resting => "💤",
        CompanionState.Celebrating => "✦",
        _ => ""
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RewardBalanceText))]
    public partial int? RewardBalance { get; set; }

    public string RewardBalanceText =>
        RewardBalance?.ToString() ?? "—";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRewardMessage))]
    public partial string RewardMessage { get; set; } = "";

    public bool HasRewardMessage =>
        !string.IsNullOrEmpty(RewardMessage);

    public AsyncRelayCommand RenameCompanionCommand { get; }

    public AsyncRelayCommand StartCommand { get; }
    public AsyncRelayCommand PauseCommand { get; }
    public AsyncRelayCommand ResumeCommand { get; }
    public AsyncRelayCommand CompleteCommand { get; }
    public AsyncRelayCommand EndEarlyCommand { get; }

    public MainViewModel(
        FocusSessionManagementUseCase focusSessions,
        GetRewardBalanceUseCase getRewardBalance,
        CompanionProfileManagementUseCase companionProfiles)
    {
        _focusSessions = focusSessions;
        _getRewardBalance = getRewardBalance;
        _companionProfiles = companionProfiles;

        RenameCompanionCommand = new AsyncRelayCommand(
            RenameCompanionFromUiAsync,
            CanRenameCompanion);

        StartCommand = new AsyncRelayCommand(StartFromUiAsync, CanStart);
        PauseCommand = new AsyncRelayCommand(PauseFromUiAsync, CanPause);
        ResumeCommand = new AsyncRelayCommand(ResumeFromUiAsync, CanResume);
        CompleteCommand = new AsyncRelayCommand(CompleteFromUiAsync, CanComplete);
        EndEarlyCommand = new AsyncRelayCommand(EndEarlyFromUiAsync, CanEndEarly);

        _refreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _refreshTimer.Tick += async (_, _) => await RefreshOnTickAsync();
    }

    partial void OnCurrentSessionChanged(
        FocusSessionDto? oldValue,
        FocusSessionDto? newValue)
    {
        TimerText = FormatTime(newValue?.RemainingTime ?? TimeSpan.FromMinutes(25));
        SessionPhase = newValue is null ? "Ready to focus" : $"Session: {newValue.Status}";

        var previousState =
            CompanionStateResolver.Resolve(oldValue?.Status);

        if (previousState != CurrentCompanionState)
        {
            OnPropertyChanged(nameof(CurrentCompanionState));
            OnPropertyChanged(nameof(CompanionMoodText));
            OnPropertyChanged(nameof(CompanionEyes));
            OnPropertyChanged(nameof(CompanionAccessory));
        }

        RefreshCommandStates();
    }

    partial void OnCurrentCompanionChanged(
        CompanionProfileDto? value)
    {
        CompanionNameInput = value?.Name ?? "";

        OnPropertyChanged(nameof(CompanionDisplayName));

        RenameCompanionCommand.NotifyCanExecuteChanged();
    }

    private bool CanRenameCompanion()
    {
        return IsReady && CurrentCompanion is not null;
    }

    private async Task RenameCompanionFromUiAsync()
    {
        try
        {
            await RenameCompanionAsync(CompanionNameInput);

            CompanionFeedback = "Name updated!";
        }
        catch (Exception exception)
        {
            CompanionFeedback = exception.Message;
        }
    }

    partial void OnIsReadyChanged(bool value)
    {
        RefreshCommandStates();
    }

    private void RefreshCommandStates()
    {
        RenameCompanionCommand.NotifyCanExecuteChanged();
        StartCommand.NotifyCanExecuteChanged();
        PauseCommand.NotifyCanExecuteChanged();
        ResumeCommand.NotifyCanExecuteChanged();
        CompleteCommand.NotifyCanExecuteChanged();
        EndEarlyCommand.NotifyCanExecuteChanged();
    }

    private bool HasActiveSession => CurrentSession is
    {
        Status: FocusSessionStatus.Running or FocusSessionStatus.Paused
    };

    private bool CanStart() => IsReady && !HasActiveSession;
    private bool CanPause() => IsReady && CurrentSession?.Status == FocusSessionStatus.Running;
    private bool CanResume() => IsReady && CurrentSession?.Status == FocusSessionStatus.Paused;
    private bool CanComplete() => IsReady && HasActiveSession &&
        CurrentSession!.RemainingTime == TimeSpan.Zero;
    private bool CanEndEarly() => IsReady && HasActiveSession &&
        CurrentSession!.RemainingTime > TimeSpan.Zero;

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

        CurrentSession = await _focusSessions.RecoverActiveSessionAsync();

        RewardBalance = await _getRewardBalance.ExecuteAsync();

        CurrentCompanion =
            await _companionProfiles.GetOrCreateAsync();

        if (CurrentSession is null)
        {
            Greeting = "Welcome to Little Hours!";
            StatusMessage = "Choose an activity and start focusing.";
        }
        else
        {
            Greeting = CurrentSession.Activity;
            ActivityInput = CurrentSession.Activity;
            StatusMessage = "Previous session restored. Resume when you are ready.";
        }

        IsReady = true;
        _refreshTimer.Start();
    }

    public async Task<CompanionProfileDto> RenameCompanionAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        await _operationGate.WaitAsync(cancellationToken);

        try
        {
            var updated = await _companionProfiles.RenameAsync(
                name,
                cancellationToken);

            CurrentCompanion = updated;

            return updated;
        }
        finally
        {
            _operationGate.Release();
        }
    }

    public Task<FocusSessionDto> StartFocusAsync(
        string activity,
        int durationMinutes,
        CancellationToken cancellationToken = default)
    {
        return RunOperationAsync(
            () => _focusSessions.StartAsync(activity, durationMinutes, cancellationToken),
            "Focus session running.",
            cancellationToken);
    }

    public Task<FocusSessionDto> PauseFocusAsync(CancellationToken cancellationToken = default)
    {
        return RunOperationAsync(
            () => _focusSessions.PauseAsync(RequireSessionId(), cancellationToken),
            "Focus session paused.",
            cancellationToken);
    }

    public Task<FocusSessionDto> ResumeFocusAsync(CancellationToken cancellationToken = default)
    {
        return RunOperationAsync(
            () => _focusSessions.ResumeAsync(RequireSessionId(), cancellationToken),
            "Focus session resumed.",
            cancellationToken);
    }

    private async Task<FocusSessionDto> CompleteFocusAsync()
    {
        await _operationGate.WaitAsync();

        try
        {
            return await CompleteWithinGateAsync(RequireSessionId());
        }
        finally
        {
            _operationGate.Release();
        }
    }

    private async Task<FocusSessionDto> CompleteWithinGateAsync(
        Guid sessionId)
    {
        var previousBalance = RewardBalance;

        var updated = await _focusSessions.CompleteAsync(sessionId);

        CurrentSession = updated;
        Greeting = updated.Activity;
        StatusMessage = "Focus session completed!";
        RewardMessage = "";

        try
        {
            RewardBalance = await _getRewardBalance.ExecuteAsync();

            if (previousBalance.HasValue)
            {
                var earned = RewardBalance.Value - previousBalance.Value;

                if (earned > 0)
                {
                    RewardMessage = $"+{earned} {(earned == 1 ? "coin" : "coins")} earned!";
                }
            }
        }
        catch (Exception)
        {
            RewardBalance = null;

            StatusMessage =
                "Focus session completed, but coin balance could not be refreshed.";
        }

        return updated;
    }

    private Task<FocusSessionDto> EndEarlyFocusAsync()
    {
        return RunOperationAsync(
            () => _focusSessions.EndEarlyAsync(RequireSessionId()),
            "Focus session ended early.");
    }

    private async Task<FocusSessionDto> RunOperationAsync(
        Func<Task<FocusSessionDto>> operation,
        string successMessage,
        CancellationToken cancellationToken = default)
    {
        await _operationGate.WaitAsync(cancellationToken);
        try
        {
            var updated = await operation();
            CurrentSession = updated;
            Greeting = updated.Activity;
            StatusMessage = successMessage;
            RewardMessage = "";

            if (updated.Status == FocusSessionStatus.Running)
            {
                _refreshTimer.Start();
            }

            return updated;
        }
        finally
        {
            _operationGate.Release();
        }
    }

    private Guid RequireSessionId()
    {
        return CurrentSession?.Id ?? throw new InvalidOperationException(
            "No focus session is selected.");
    }

    private async Task StartFromUiAsync()
    {
        if (!int.TryParse(DurationMinutesInput, out var minutes) || minutes is < 1 or > 240)
        {
            StatusMessage = "Duration must be between 1 and 240 minutes.";
            return;
        }

        if (string.IsNullOrWhiteSpace(ActivityInput))
        {
            StatusMessage = "Enter an activity name.";
            return;
        }

        try
        {
            await StartFocusAsync(ActivityInput.Trim(), minutes);
        }
        catch (Exception exception)
        {
            StatusMessage = $"Could not start focus: {exception.Message}";
        }
    }

    private async Task PauseFromUiAsync()
    {
        try { await PauseFocusAsync(); }
        catch (Exception exception) { StatusMessage = $"Could not pause: {exception.Message}"; }
    }

    private async Task ResumeFromUiAsync()
    {
        try { await ResumeFocusAsync(); }
        catch (Exception exception) { StatusMessage = $"Could not resume: {exception.Message}"; }
    }

    private async Task CompleteFromUiAsync()
    {
        try { await CompleteFocusAsync(); }
        catch (Exception exception) { StatusMessage = $"Could not complete: {exception.Message}"; }
    }

    private async Task EndEarlyFromUiAsync()
    {
        try { await EndEarlyFocusAsync(); }
        catch (Exception exception) { StatusMessage = $"Could not end session: {exception.Message}"; }
    }

    private async Task RefreshOnTickAsync()
    {
        if (!IsReady || CurrentSession?.Status != FocusSessionStatus.Running)
        {
            return;
        }

        if (!await _operationGate.WaitAsync(0))
        {
            return;
        }

        try
        {
            var updated = await _focusSessions.GetAsync(CurrentSession.Id);

            if (updated is null)
            {
                _refreshTimer.Stop();
                StatusMessage = "Current focus session could not be found.";
                CurrentSession = null;
                return;
            }

            CurrentSession = updated;

            if (updated.Status == FocusSessionStatus.Running &&
                updated.RemainingTime == TimeSpan.Zero)
            {
                await CompleteWithinGateAsync(updated.Id);
            }
        }
        catch (Exception exception)
        {
            _refreshTimer.Stop();
            StatusMessage = $"Timer refresh failed: {exception.Message}";
        }
        finally
        {
            _operationGate.Release();
        }
    }

    public async Task PrepareForShutdownAsync(CancellationToken cancellationToken = default)
    {
        _refreshTimer.Stop();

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

        await _operationGate.WaitAsync(cancellationToken);
        try
        {
            CurrentSession = await _focusSessions.PauseActiveSessionAsync(cancellationToken);
            StatusMessage = CurrentSession is null
                ? "No active focus session to save."
                : "Focus session saved as paused.";
        }
        finally
        {
            _operationGate.Release();
        }
    }

    public void ReportInitializationFailure(Exception exception)
    {
        IsReady = false;
        Greeting = "Little Hours could not initialize.";
        StatusMessage = exception.Message;
    }

    public void ReportShutdownFailure(Exception exception)
    {
        StatusMessage = $"Could not save focus session: {exception.Message}";
    }

    private static string FormatTime(TimeSpan remaining)
    {
        if (remaining < TimeSpan.Zero)
        {
            remaining = TimeSpan.Zero;
        }

        var hours = (int)remaining.TotalHours;
        return hours > 0
            ? $"{hours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}"
            : $"{(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}";
    }
}
