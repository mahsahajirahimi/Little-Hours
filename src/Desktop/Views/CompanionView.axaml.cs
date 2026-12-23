using System;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Desktop.ViewModels;
using LittleHours.Domain.Enums.Companion;

namespace Desktop.Views;

public partial class CompanionView : UserControl
{
    private readonly DispatcherTimer _animationTimer;
    private readonly Stopwatch _clock = new();
    private readonly TranslateTransform _motion = new();

    private CompanionState? _lastState;
    private double _stateStartedAt;

    public CompanionView()
    {
        AvaloniaXamlLoader.Load(this);

        var avatar = this.FindControl<Canvas>("AvatarCanvas")
            ?? throw new InvalidOperationException(
                "Companion avatar was not found.");

        avatar.RenderTransform = _motion;

        _animationTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };

        _animationTimer.Tick += (_, _) => UpdateAnimation();

        AttachedToVisualTree += (_, _) =>
        {
            _lastState = null;
            _clock.Restart();
            _animationTimer.Start();
        };

        DetachedFromVisualTree += (_, _) =>
        {
            _animationTimer.Stop();
            _clock.Stop();
            _motion.Y = 0;
        };
    }

    private void UpdateAnimation()
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        var state = viewModel.CurrentCompanionState;
        var now = _clock.Elapsed.TotalSeconds;

        if (_lastState != state)
        {
            _lastState = state;
            _stateStartedAt = now;
        }

        var elapsed = now - _stateStartedAt;

        _motion.Y = state switch
        {
            CompanionState.Idle =>
                Math.Sin(elapsed * 2) * 2,

            CompanionState.Focusing =>
                Math.Sin(elapsed * 2.5) * 0.8,

            CompanionState.Resting =>
                Math.Sin(elapsed * 1.5) * 1.2,

            CompanionState.Celebrating when elapsed < 3 =>
                -Math.Abs(Math.Sin(elapsed * 8)) * 6,

            CompanionState.Celebrating =>
                Math.Sin(elapsed * 2) * 2,

            _ => 0
        };
    }
}
