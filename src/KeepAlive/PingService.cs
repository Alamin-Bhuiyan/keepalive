using System.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace KeepAlive;

/// <summary>
/// Every tick: call our own public URL (resets the host's idle timer), then the one
/// project that has waited longest. All projects are covered once per window.
/// </summary>
public class PingService(
    IServiceScopeFactory scopes, IHttpClientFactory http, IConfiguration config, ILogger<PingService> log)
    : BackgroundService
{
    public static readonly TimeSpan MaxTick = TimeSpan.FromMinutes(5);

    public static TimeSpan Tick(int projects, double windowMinutes) =>
        TimeSpan.FromMinutes(Math.Clamp(windowMinutes / Math.Max(projects, 1), 0.1, MaxTick.TotalMinutes));

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        var window = config.GetValue("PING_WINDOW_MINUTES", 20.0);
        var selfUrl = config["SELF_URL"]?.TrimEnd('/');
        if (string.IsNullOrEmpty(selfUrl))
            log.LogError("SELF_URL is not set. The host will stop this app when it is idle.");

        var databaseReady = false;
        while (!stop.IsCancellationRequested)
        {
            var clock = Stopwatch.StartNew();
            var tick = MaxTick;

            // Before any database work, so a database outage cannot stop the keep-alive.
            if (!string.IsNullOrEmpty(selfUrl))
                log.LogInformation("Self ping: {Result}", await Ping(selfUrl + "/health", stop));

            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<Db>();
                if (!databaseReady)
                {
                    await db.Database.EnsureCreatedAsync(stop);
                    databaseReady = true;
                }

                tick = Tick(await db.Projects.CountAsync(stop), window);

                // SQL Server sorts NULL first, so new projects are next in line.
                var next = await db.Projects.AsNoTracking()
                    .OrderBy(p => p.LastPingUtc).ThenBy(p => p.Id).FirstOrDefaultAsync(stop);
                if (next is not null)
                {
                    var result = await Ping(next.Url, stop);
                    log.LogInformation("{Name}: {Result}", next.Name, result);
                    // ExecuteUpdate: no error if the project was deleted during the ping.
                    await db.Projects.Where(p => p.Id == next.Id).ExecuteUpdateAsync(s => s
                        .SetProperty(p => p.LastPingUtc, DateTime.UtcNow)
                        .SetProperty(p => p.LastResult, result), stop);
                }
            }
            catch (Exception e) when (!stop.IsCancellationRequested)
            {
                // An escaped exception would stop the whole web app.
                log.LogError(e, "Ping round failed");
            }

            var rest = tick - clock.Elapsed;
            if (rest > TimeSpan.Zero)
                await Task.Delay(rest, stop);
        }
    }

    private async Task<string> Ping(string url, CancellationToken stop)
    {
        var clock = Stopwatch.StartNew();
        try
        {
            using var client = http.CreateClient("ping");
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, stop);
            return $"{(int)response.StatusCode} in {clock.ElapsedMilliseconds} ms";
        }
        catch (Exception e) when (!stop.IsCancellationRequested)
        {
            return e is TaskCanceledException ? "Timeout" : $"Failed: {e.GetType().Name}";
        }
    }
}
