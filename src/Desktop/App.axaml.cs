using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Desktop.ViewModels;
using Desktop.Views;
using LittleHours.Application.UseCases.Focus;
using LittleHours.Application.UseCases.Companion;
using LittleHours.Application.Contracts.Rewards;
using LittleHours.Application.UseCases.Rewards;
using LittleHours.Infrastructure.Persistence.Repositories;
using LittleHours.Infrastructure.DependencyInjection;
using LittleHours.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;

namespace Desktop;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;
    private IServiceScope? _appScope;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = new ServiceCollection();

            services.AddInfrastructure();
            services.AddScoped<FocusSessionManagementUseCase>();
            services.AddScoped<IRewardWalletRepository, RewardWalletRepository>();
            services.AddScoped<GrantFocusRewardUseCase>();
            services.AddScoped<GetRewardBalanceUseCase>();
            services.AddScoped<CompanionProfileManagementUseCase>();

            services.AddSingleton<
                LittleHours.Application.UseCases.Room.RoomItemCatalog>();

            services.AddScoped<
                LittleHours.Application.UseCases.Room.RoomProfileManagementUseCase>();

            _serviceProvider = services.BuildServiceProvider();
            _appScope = _serviceProvider.CreateScope();

            var provider = _appScope.ServiceProvider;

            var dbContext =
                provider.GetRequiredService<FocusDbContext>();

            var useCase =
                provider.GetRequiredService<FocusSessionManagementUseCase>();

            var rewardBalanceUseCase =
                provider.GetRequiredService<GetRewardBalanceUseCase>();

            var companionProfileUseCase =
                provider.GetRequiredService<CompanionProfileManagementUseCase>();

            var viewModel = new MainViewModel(
                useCase,
                rewardBalanceUseCase,
                companionProfileUseCase);

            var mainWindow = new MainWindow
            {
                DataContext = viewModel
            };

            mainWindow.Opened += async (_, _) =>
            {
                try
                {
                    await viewModel.InitializeAsync(
                        () => dbContext.Database.MigrateAsync());
                }
                catch (Exception exception)
                {
                    Trace.TraceError(
                        $"Application initialization failed: {exception}");

                    viewModel.ReportInitializationFailure(exception);
                }
            };

            desktop.MainWindow = mainWindow;

            desktop.Exit += (_, _) =>
            {
                _appScope?.Dispose();
                _appScope = null;

                _serviceProvider?.Dispose();
                _serviceProvider = null;
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
