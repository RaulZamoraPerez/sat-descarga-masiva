using System;
using System.Threading.Tasks;

namespace SatDescargaMasiva.Caching;

public interface ISatTokenCache
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string token, TimeSpan expiration);
}
