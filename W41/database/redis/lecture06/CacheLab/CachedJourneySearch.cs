using System.Text.Json;
using System.Text.Json.Serialization;
using MongoDB.Driver;
using StackExchange.Redis;

public sealed class CachedJourneySearch
{
    private const int SchemaVersion = 2;

    private readonly MongoJourneySearch source;
    private readonly IDatabase cache;
    private readonly TimeSpan expiry;
    private readonly JsonSerializerOptions jsonOptions = new(JsonSerializerDefaults.Web);

    public CachedJourneySearch(
        MongoJourneySearch source,
        IDatabase cache,
        TimeSpan? expiry = null)
    {
        this.source = source ?? throw new ArgumentNullException(nameof(source));
        this.cache = cache ?? throw new ArgumentNullException(nameof(cache));
        this.expiry = expiry ?? TimeSpan.FromSeconds(20);
        if (this.expiry <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(expiry), "Expiry must be positive.");
        }
    }

    public async Task<List<Journey>> SearchAsync(SearchRequest request)
    {
        var key = SearchCacheKey.Build(request);
        string? cachedJson = null;
        var readFailed = false;

        try
        {
            var cachedValue = await cache.StringGetAsync(key);
            if (cachedValue.HasValue)
            {
                cachedJson = cachedValue.ToString();
            }
        }
        catch (RedisException)
        {
            readFailed = true;
            Console.WriteLine("cache unavailable");
        }

        if (cachedJson is not null)
        {
            var cachedItems = TryReadItems(cachedJson);
            if (cachedItems is not null)
            {
                Console.WriteLine("hit");
                return cachedItems;
            }

            Console.WriteLine("invalid");
        }
        else if (!readFailed)
        {
            Console.WriteLine("miss");
        }

        var items = await source.Fetch(request);
        var envelope = new CacheEnvelope
        {
            SchemaVersion = SchemaVersion,
            CachedAtUtc = DateTimeOffset.UtcNow,
            Items = items
        };

        try
        {
            var json = JsonSerializer.Serialize(envelope, jsonOptions);
            await cache.StringSetAsync(key, json, expiry);
        }
        catch (RedisException)
        {
            Console.WriteLine("cache write unavailable");
        }

        return items;
    }

    private List<Journey>? TryReadItems(string json)
    {
        CacheEnvelope? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<CacheEnvelope>(json, jsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }

        if (envelope is null ||
            envelope.SchemaVersion != SchemaVersion ||
            envelope.CachedAtUtc == default ||
            envelope.Items is null ||
            envelope.Items.Any(item => !IsValid(item)))
        {
            return null;
        }

        return envelope.Items;
    }

    private static bool IsValid(Journey? item) =>
        item is not null &&
        !string.IsNullOrEmpty(item.CityId) &&
        !string.IsNullOrEmpty(item.RouteId) &&
        !string.IsNullOrEmpty(item.FromStopId) &&
        !string.IsNullOrEmpty(item.ToStopId) &&
        !string.IsNullOrEmpty(item.TripId) &&
        item.DepartureUtc != default &&
        item.ArrivalUtc > item.DepartureUtc &&
        item.AvailableSeats >= 0 &&
        item.Price >= 0 &&
        !string.IsNullOrEmpty(item.Currency);

    private sealed class CacheEnvelope
    {
        [JsonRequired]
        public int SchemaVersion { get; init; }

        [JsonRequired]
        public DateTimeOffset CachedAtUtc { get; init; }

        [JsonRequired]
        public List<Journey>? Items { get; init; }
    }
}
