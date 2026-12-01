## 2. Choose a cache key

| Item | Value |
|---|---|
| Key | `search:LAB06:CPH:STOP-NORREPORT:STOP-AIRPORT` |
| Morning result stored in Redis | [{\"cityId\":\"CPH\",\"routeId\":\"LINE-M2\",\"fromStopId\":\"STOP-NORREPORT\",\"toStopId\":\"STOP-AIRPORT\",\"tripId\":\"LAB05-T-OK\",\"departureUtc\":\"2026-10-02T06:20:00+00:00\",\"arrivalUtc\":\"2026-10-02T06:40:00+00:00\",\"availableSeats\":10,\"price\":36.00,\"currency\":\"DKK\"}] |
| Uncached evening result | [] |
| Value retrieved from Redis | [{\"cityId\":\"CPH\",\"routeId\":\"LINE-M2\",\"fromStopId\":\"STOP-NORREPORT\",\"toStopId\":\"STOP-AIRPORT\",\"tripId\":\"LAB05-T-OK\",\"departureUtc\":\"2026-10-02T06:20:00+00:00\",\"arrivalUtc\":\"2026-10-02T06:40:00+00:00\",\"availableSeats\":10,\"price\":36.00,\"currency\":\"DKK\"}] |

The incomplete key includes the city and stop IDs but omits the search date and time range. Redis therefore treats the morning and evening searches as the same cache entry. The evening search correctly returns `[]` when run uncached, while looking up the shared key still returns the morning result stored there.

## 3. Cache the journey search

Run this to test the cache-aside wrapper:

```sh
dotnet run --project database/redis/lecture06/CacheLab
```

## 4. Test the cached search

Record the values printed by the program for each run. Use `evening` as an argument for the evening search; no argument runs the morning search. Run each pair within the 20-second expiry.

| Test / run | Cache key | Data source | Returned trip IDs | MongoDB-call count | Elapsed time |
|---|---|---|---|---:|---:|
| A: morning, first run | `search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T06%3A00%3A00.0000000Z:2026-10-02T07%3A00%3A00.0000000Z` | MongoDB | `LAB05-T-OK` | 1 | 48.53 ms |
| A: morning, second run | `search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T06%3A00%3A00.0000000Z:2026-10-02T07%3A00%3A00.0000000Z` | Redis | `LAB05-T-OK` | 0 | 22.31 ms |
| B: evening, first run | `search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T18%3A00%3A00.0000000Z:2026-10-02T19%3A00%3A00.0000000Z` | MongoDB | (none; empty result `[]`) | 1 | 52.97 ms |
| B: evening, second run | `search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T18%3A00%3A00.0000000Z:2026-10-02T19%3A00%3A00.0000000Z` | Redis | (none; cached empty result `[]`) | 0 | 24.37 ms |
| C: after expiry | `search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T06%3A00%3A00.0000000Z:2026-10-02T07%3A00%3A00.0000000Z` | MongoDB | `LAB05-T-OK` | 1 | 53.12 ms |
| D: malformed JSON | `search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T06%3A00%3A00.0000000Z:2026-10-02T07%3A00%3A00.0000000Z` | MongoDB (invalid cache rejected) | `LAB05-T-OK` | 1 | 63.67 ms |
| D: wrong schema version | `search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T06%3A00%3A00.0000000Z:2026-10-02T07%3A00%3A00.0000000Z` | MongoDB (invalid cache rejected) | `LAB05-T-OK` | 1 | 58.41 ms |
| D: missing `items` | `search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T06%3A00%3A00.0000000Z:2026-10-02T07%3A00%3A00.0000000Z` | MongoDB (invalid cache rejected) | `LAB05-T-OK` | 1 | 57.12 ms |

## 5. Cancel a cached departure

A passenger may still see LAB05-T-OK after it has been cancelled in MongoDB, because Redis contains an older result. Once that cache entry is deleted, the next search checks MongoDB, sees the cancellation, and returns [].
If MongoDB had not yet received the cancellation, a cache miss would find the trip still scheduled and store it in Redis again.
A stale-write race is also possible: a search reads the scheduled trip from MongoDB, then pauses. The cancellation is saved and the cache entry deleted, but the search later resumes and writes its old result to Redis. The cancelled trip is now back in the cache.

## 6. Stop Redis

| Test | Redis | MongoDB | Result / trip IDs | MongoDB-call count | Elapsed time |
|---|---|---|---|---:|---:|
| A: Redis unavailable | Stopped | Running | MongoDB fallback: `LAB05-T-OK` | 1 | 11010.58 ms |
| B: Redis and MongoDB unavailable | Stopped | Stopped | Search error (MongoDB server-selection timeout); no result returned | 1 | 7024.40 ms |

## 7. Send several searches at once

Delete the morning key, then run the concurrent test mode from PowerShell:

```powershell
docker compose exec -T redis redis-cli DEL 'search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T06%3A00%3A00.0000000Z:2026-10-02T07%3A00%3A00.0000000Z'
dotnet run --project database\redis\lecture06\CacheLab -- concurrent
```

Concurrent mode sends two batches of ten identical morning searches, with a 200 ms delay before each MongoDB query. Record actual per-batch MongoDB call counts and elapsed times.

| Batch | Cache key | Requests | MongoDB calls | Data source | Elapsed time |
|---|---|---:|---:|---|---:|
| First batch | `search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T06%3A00%3A00.0000000Z:2026-10-02T07%3A00%3A00.0000000Z` | 10 | 10 | MongoDB | 269.09 ms |
| Second batch | `search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T06%3A00%3A00.0000000Z:2026-10-02T07%3A00%3A00.0000000Z` | 10 | 0 | Redis | 5.30 ms |

The first batch may issue duplicate MongoDB lookups because all requests can miss Redis before any one of them finishes MongoDB and writes the result to the cache. Each request that observes the miss proceeds independently. The second batch should find the cached value.

## 8. Try a seat counter

The Lua script is saved at `database/redis/lecture06/decrement_if_positive.lua`. Run these commands from the repository root to create and inspect separate per-trip counters:

```powershell
docker compose exec -T redis redis-cli SET availability:LAB06:TRIP-ONE 0 EX 60
docker compose exec -T redis redis-cli SET availability:LAB06:TRIP-TWO 10 EX 60
docker compose exec -T redis redis-cli MGET availability:LAB06:TRIP-ONE availability:LAB06:TRIP-TWO
docker compose exec -T redis redis-cli DEL availability:LAB06:TRIP-ONE
docker compose exec -T redis redis-cli GET availability:LAB06:TRIP-ONE
```

Record the values observed:

| Check | Observed value |
|---|---|
| TRIP-ONE before deletion | `0` |
| TRIP-TWO | `10` |
| TRIP-ONE after deletion | Missing (`GET` produced no value) |

The decrement script returned `0` on the first attempt and `-1` on the second; `GET` confirmed the stored count stayed at `0`. After deletion, the script reported `availability unknown`.

A key containing only route and date cannot distinguish the remaining seats for two trips on that route and date. A stored `0` means availability is known and no seats remain; a missing key means availability is unknown, such as when it has expired or was deleted.

Test the atomic decrement script:

```powershell
docker compose exec -T redis redis-cli SET availability:LAB06:TRIP-ONE 1 EX 60
docker compose exec -T redis redis-cli --eval /scripts/lecture06/decrement_if_positive.lua availability:LAB06:TRIP-ONE
docker compose exec -T redis redis-cli --eval /scripts/lecture06/decrement_if_positive.lua availability:LAB06:TRIP-ONE
docker compose exec -T redis redis-cli GET availability:LAB06:TRIP-ONE
docker compose exec -T redis redis-cli DEL availability:LAB06:TRIP-ONE
docker compose exec -T redis redis-cli --eval /scripts/lecture06/decrement_if_positive.lua availability:LAB06:TRIP-ONE
```

The script atomically decrements this Redis counter, returning `0` when its one seat is consumed and `-1` on the next attempt; the stored value remains `0`. After deletion, it reports `availability unknown`. This operation only changes an availability counter in Redis: it does not reserve a seat in PostgreSQL, create a ticket, or take payment. Completing a purchase requires durable ticket and inventory updates plus payment handling; the counter alone is not a purchase transaction.

## 9. Decide what belongs in Redis

Test storing, reading and deleting representative route and stop values:

```powershell
docker compose exec -T redis redis-cli SET route:LAB06:LINE-M2 '{"id":"LINE-M2","cityId":"CPH","mode":"metro","shortName":"M2"}' EX 86400
docker compose exec -T redis redis-cli GET route:LAB06:LINE-M2
docker compose exec -T redis redis-cli DEL route:LAB06:LINE-M2
docker compose exec -T redis redis-cli SET stop:LAB06:STOP-AIRPORT '{"id":"STOP-AIRPORT","cityId":"CPH","name":"Copenhagen Airport"}' EX 86400
docker compose exec -T redis redis-cli GET stop:LAB06:STOP-AIRPORT
docker compose exec -T redis redis-cli DEL stop:LAB06:STOP-AIRPORT
```

Observed results: both `SET` commands returned `OK`; `GET route:LAB06:LINE-M2` returned `{id:LINE-M2,cityId:CPH,mode:metro,shortName:M2}` and `GET stop:LAB06:STOP-AIRPORT` returned `{id:STOP-AIRPORT,cityId:CPH,name:Copenhagen Airport}`. Both `DEL` commands returned `1`, confirming each key was removed.

For expiry choices, the proposed 30 minutes for search results and 8 hours for seat counts are long for data that can change during active service. A short search expiry limits stale journey/cancellation results. Seat availability is purchase-critical, so Redis should not be the authority; even a short-lived cached count can be stale, and reservation must be checked atomically against the authoritative inventory.

| Data | Example key | Example value | Source of truth | Chosen expiry | Who updates it; deletion and fallback |
|---|---|---|---|---|---|
| Search results | `search:LAB06:v2:CPH:STOP-NORREPORT:STOP-AIRPORT:2026-10-02T06%3A00%3A00.0000000Z:2026-10-02T07%3A00%3A00.0000000Z` | JSON journey result array | MongoDB `journey_search` | 1 minute | Search service populates on a miss. Expire/delete on cancellation or schedule/price changes; fetch again from MongoDB when absent or invalid. |
| Trip availability | `availability:LAB06:TRIP-M2-20260429-0800` | `118` (capacity 120 minus 2 reserved) | PostgreSQL `trips` | 5 seconds for display only; never use this cached copy to authorize a purchase | Ticketing service updates inventory after reservation/cancellation. Invalidate on every inventory change; fetch from PostgreSQL on miss and validate/reserve transactionally there. |
| Route information | `route:LAB06:LINE-M2` | `{"id":"LINE-M2","cityId":"CPH","mode":"metro","shortName":"M2"}` | PostgreSQL `routes` and `route_stops` | 24 hours | Route administration updates it. Delete/invalidate after route or stop-order edits; fetch from PostgreSQL on miss. |
| Stop information | `stop:LAB06:STOP-AIRPORT` | `{"id":"STOP-AIRPORT","cityId":"CPH","name":"Copenhagen Airport"}` | PostgreSQL `stops` | 24 hours | Stop administration updates it. Delete/invalidate after stop detail edits; fetch from PostgreSQL on miss. |

For journey search outside this lab, a 1-minute expiry is a cautious starting point: it reduces repeated MongoDB reads while limiting the time a cancellation or schedule change can remain hidden. It does not guarantee freshness—an update can occur immediately after a cache fill, and a delayed in-progress search can write an older result after invalidation. Event-driven invalidation can reduce that window but does not eliminate races without coordinating writes.

Two searches made a minute apart share a cache entry only when all key inputs are identical, including the absolute start and end timestamps. A complete key includes the time range, so a search whose requested range shifts by a minute gets a different key; identical searches reuse the same entry until it expires or is deleted.