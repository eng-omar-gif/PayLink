using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PayLink.Infrastructure.Persistence;

namespace PayLink.Infrastructure.Configuration;

/// <summary>Holds database-backed administrator overrides and exposes them immediately to rule providers.</summary>
public sealed class RuntimeBusinessRuleStore
{
    private readonly ConcurrentDictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);
    public string? Get(string key) => _values.TryGetValue(key, out var value) ? value : null;
    public void Set(string key, string value) => _values[key] = value;
    public void Load(IEnumerable<AdminBusinessRuleOverride> settings)
    {
        foreach (var setting in settings) Set(setting.Key, setting.Value);
    }
}

/// <summary>Loads persisted rule overrides after database migrations complete.</summary>
public sealed class BusinessRuleOverrideLoader(IServiceScopeFactory scopes, RuntimeBusinessRuleStore store) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
        store.Load(await db.AdminBusinessRuleOverrides.AsNoTracking().ToListAsync(cancellationToken));
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
