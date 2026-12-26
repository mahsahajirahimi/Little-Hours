using LittleHours.Application.Contracts.Focus;
using LittleHours.Application.Contracts.Companion;
using LittleHours.Infrastructure.Persistence;
using LittleHours.Infrastructure.Persistence.Repositories;
using LittleHours.Infrastructure.Persistence.Transactions;
using LittleHours.Infrastructure.SystemIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LittleHours.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services)
    {
        services.AddDbContext<FocusDbContext>(options =>
            options.UseSqlite(
                FocusDatabase.GetDefaultConnectionString()));

        services.AddScoped<
            IFocusSessionRepository,
            FocusSessionRepository>();

        services.AddScoped<
            IFocusCompletionTransaction,
            EfFocusCompletionTransaction>();

        services.AddScoped<
            ICompanionProfileRepository,
            CompanionProfileRepository>();

        services.AddSingleton<IClock, SystemClock>();

        services.AddScoped<
            LittleHours.Application.Contracts.Room.IRoomProfileRepository,
            LittleHours.Infrastructure.Persistence.Repositories.RoomProfileRepository>();

        return services;
    }
}
