using CreditLedger.Core.Abstractions;
using CreditLedger.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CreditLedger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<LedgerDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<SqlAdjustmentRepository>();
        services.AddScoped<IAdjustmentWriter>(sp => sp.GetRequiredService<SqlAdjustmentRepository>());
        services.AddScoped<IAdjustmentReader>(sp => sp.GetRequiredService<SqlAdjustmentRepository>());
        
        return services;
    }
}