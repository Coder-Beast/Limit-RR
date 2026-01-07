using Microsoft.Extensions.Caching.Memory;

namespace Limit_RR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

public class RateLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IMemoryCache _cache;
    private readonly ILogger<RateLimitMiddleware> _logger;
    
    private static readonly object _lock = new();
    public RateLimitMiddleware(RequestDelegate next, IMemoryCache cache, ILogger<RateLimitMiddleware> logger)
    {
        _next = next;
        _cache = cache;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var ip = context.Request.Headers["X-Forwarded-For"].FirstOrDefault() ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        int currentCount;
        bool isBlocked = false;
        lock (_lock)
        {
            _cache.TryGetValue(ip, out currentCount);
            
            if (currentCount >= 10)
                isBlocked = true;
            else
            {
                currentCount++;
                var cacheEntryOptions = new MemoryCacheEntryOptions().SetAbsoluteExpiration( TimeSpan.FromSeconds(10));
                
                cacheEntryOptions.SetAbsoluteExpiration( TimeSpan.FromSeconds(10) );
                _cache.Set(ip, currentCount, cacheEntryOptions);
            }
        }

        if (isBlocked)
        {
            _logger.LogWarning($"⛔ BLOCKED IP: {ip} | Count: {currentCount}");
            context.Response.StatusCode = 429;
            return;
        }
        _logger.LogInformation($"✅ Allowed IP: {ip} | New Count: {currentCount}");
        await _next.Invoke(context);
        
       
    }
}