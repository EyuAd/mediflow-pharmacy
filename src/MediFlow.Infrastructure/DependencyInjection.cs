using MediFlow.Application.Identity;
using MediFlow.Infrastructure.Identity;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMediFlowInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<MediFlowDbContext>(options => options.UseNpgsql(connectionString));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IPasswordHasher, Argon2PasswordHasher>();
        services.AddScoped<IIdentityService, IdentityService>();
        return services;
    }
}

