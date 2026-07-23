using Microsoft.Extensions.DependencyInjection.Extensions;
using SatDescargaMasiva;
using SatDescargaMasiva.Caching;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSatDescargaMasivaClient(this IServiceCollection services)
    {
        services.TryAddSingleton<ISatTokenCache, InMemorySatTokenCache>();
        
        services.AddHttpClient<ISatDescargaMasivaClient, SatDescargaMasivaClient>();
        
        return services;
    }
}
