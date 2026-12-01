public static class SearchCacheKey
{
    public static string Build(SearchRequest search)
    {
        ArgumentNullException.ThrowIfNull(search);
        ArgumentException.ThrowIfNullOrEmpty(search.CityId);
        ArgumentException.ThrowIfNullOrEmpty(search.FromStopId);
        ArgumentException.ThrowIfNullOrEmpty(search.ToStopId);

        if (search.End <= search.Start)
        {
            throw new ArgumentException("The end time must be after the start time.", nameof(search));
        }

        return string.Join(':',
            "search",
            "LAB06",
            "v2",
            Part(search.CityId),
            Part(search.FromStopId),
            Part(search.ToStopId),
            Part(Instant(search.Start)),
            Part(Instant(search.End)));
    }

    private static string Part(string value) => Uri.EscapeDataString(value);

    private static string Instant(DateTimeOffset value) =>
        value.UtcDateTime.ToString(
            "O",
            System.Globalization.CultureInfo.InvariantCulture);
}
