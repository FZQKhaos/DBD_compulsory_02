using MongoDB.Driver;
using StackExchange.Redis;
using System.Text.Json;
using System.Diagnostics;

var source = new MongoJourneySearch();
var evening = args.Length == 1 && args[0] == "evening";
var concurrent = args.Length == 1 && args[0] == "concurrent";
if (args.Length > 1 || (args.Length == 1 && !evening && !concurrent))
{
    Console.Error.WriteLine("Usage: CacheLab [evening|concurrent]");
    Environment.ExitCode = 1;
    return;
}

var request = new SearchRequest("CPH", "STOP-NORREPORT", "STOP-AIRPORT",
    DateTimeOffset.Parse(evening ? "2026-10-02T18:00:00Z" : "2026-10-02T06:00:00Z"),
    DateTimeOffset.Parse(evening ? "2026-10-02T19:00:00Z" : "2026-10-02T07:00:00Z"));

var options = ConfigurationOptions.Parse("127.0.0.1:6379");
options.AbortOnConnectFail = false;
options.ConnectTimeout = 500;
options.AsyncTimeout = 500;
options.ConnectRetry = 1;

using var redis = await ConnectionMultiplexer.ConnectAsync(options);
var cachedSearch = new CachedJourneySearch(source, redis.GetDatabase());

try
{
    if (concurrent)
    {
        Console.WriteLine($"Cache key: {SearchCacheKey.Build(request)}");

        await RunConcurrentBatch("First batch");
        await RunConcurrentBatch("Second batch");
    }
    else
    {
        var stopwatch = Stopwatch.StartNew();
        var callsBefore = source.Calls;
        var result = await cachedSearch.SearchAsync(request);
        stopwatch.Stop();

        Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Console.WriteLine($"Cache key: {SearchCacheKey.Build(request)}");
        Console.WriteLine($"Data source: {(source.Calls > callsBefore ? "MongoDB" : "Redis")}");
        Console.WriteLine($"Returned trip IDs: {(result.Count == 0 ? "(none)" : string.Join(", ", result.Select(journey => journey.TripId)))}");
        Console.WriteLine($"MongoDB calls: {source.Calls - callsBefore}");
        Console.WriteLine($"Elapsed: {stopwatch.Elapsed.TotalMilliseconds:F2} ms");
    }
}
catch (MongoException exception)
{
    Console.Error.WriteLine($"Search error: {exception.Message}");
    Environment.ExitCode = 1;
}
catch (TimeoutException exception)
{
    Console.Error.WriteLine($"Search error: {exception.Message}");
    Environment.ExitCode = 1;
}

async Task RunConcurrentBatch(string label)
{
    var callsBefore = source.Calls;
    var stopwatch = Stopwatch.StartNew();
    var results = await Task.WhenAll(
        Enumerable.Range(0, 10).Select(_ => cachedSearch.SearchAsync(request)));
    stopwatch.Stop();

    var callsInBatch = source.Calls - callsBefore;
    Console.WriteLine($"{label}: 10 requests");
    Console.WriteLine($"Data source: {(callsInBatch > 0 ? "MongoDB" : "Redis")}");
    Console.WriteLine($"MongoDB calls: {callsInBatch}");
    Console.WriteLine($"Returned trip IDs: {(results[0].Count == 0 ? "(none)" : string.Join(", ", results[0].Select(journey => journey.TripId)))}");
    Console.WriteLine($"Elapsed: {stopwatch.Elapsed.TotalMilliseconds:F2} ms");
}