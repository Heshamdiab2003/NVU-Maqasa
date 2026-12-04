using Maqasa.Application.Equivalency.Services;
using Maqasa.Domain.Repositories;
using Maqasa.Infrastructure.Persistence;
using Maqasa.Infrastructure.Persistence.Repositories;
using Maqasa.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Maqasa.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? "Data Source=maqasa.db";

        services.AddDbContext<MaqasaDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<MaqasaDbContext>());
        services.AddScoped<IItemRepository, ItemRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<IEquivalencyCaseRepository, EquivalencyCaseRepository>();
        services.AddScoped<IUserRepository, UserRepository>();

        services.AddSingleton<AuthService>();
        services.AddSingleton<INormalizationService, NormalizationService>();
        services.AddSingleton<ITextSimilarityService, TextSimilarityService>();
        services.AddScoped<IDocumentExtractor, DocumentExtractor>();
        services.AddScoped<IEquivalencyMatcher, EquivalencyMatcher>();

        return services;
    }
}
