# Query optimization notes

Use the `Execution Time` from each of the five measured plans. Sort the five values to find the median. Record the smallest and largest as the range.

| Route | Query / active index | Median ms | Range ms | Scan / filter / sort observation | Top-node shared hit / read buffers | Check passes? |
| --- | --- | --- | --- | --- | --- | --- |
| R-7 | Baseline / primary key only | 6.372 | 6.266 - 6.479 | Seq Scan on trips; Filter on route_id, status and scheduled_departure_utc | 1007 / 0 | Yes |
| R-7 | Rewrite / primary key only | 6.058 | 5.992 - 6.131 | Seq Scan on trips; Filter applies UTC departure range, route_id and Scheduled status; Sort by scheduled_departure_utc, id (quicksort) | 1007 / 0 | Yes |
| R-7 | Rewrite / route-only index | 1.561 | 1.495 - 1.744 | Bitmap index scan on trips_route_id_idx, then bitmap heap scan; filters departure range and status; still sorts by departure and ID (quicksort) | 1011 / 0 | Yes |
| R-7 | Rewrite / chosen index | 0.134 | 0.132 – 0.140 | Index Scan using trips_route_departure_scheduled_idx; index condition uses the route and UTC departure range; no separate status filter; Incremental Sort by departure and ID | 33 / 0 | Yes |
| R-0 | Baseline / primary key only | 11.977 | 11.916 - 12.049 | Seq Scan on trips; Filter on route_id, status and scheduled_departure_utc | 1007 / 0 | Yes |
| R-0 | Rewrite / primary key only | 6.313 | 6.143 - 6.485 | Seq Scan on trips; Filter applies UTC departure range, route_id and Scheduled status; Sort by scheduled_departure_utc, id (top-N heapsort) | 1007 / 0 | Yes |
| R-0 | Rewrite / route-only index | 6.158 | 6.081 – 6.217 | Sequential scan; filters departure range, route and status; still sorts by departure and ID (top-N heapsort) | 1007 / 0 | Yes |
| R-0 | Rewrite / chosen index | 0.137 | 0.135 – 0.177 | Index Scan using trips_route_departure_scheduled_idx; index condition uses the route and UTC departure range; no separate status filter; Incremental Sort by departure and ID | 34 / 0 | Yes |

## Keep or remove?

- Index sizes: route-only 832 kB; chosen index 3440 kB
- Index to keep: Chosen index: trips_route_departure_scheduled_idx
- One result that supports the decision: Chosen index is faster than the route-only index
- One alternative rejected, and why:
- What changes when a scheduled departure is inserted, rescheduled or cancelled?
- Your AI prompt:
- One AI suggestion accepted, changed or rejected, and the check that decided it:

## Partitioning

| Read | Plain-table plan | Partitions actually accessed | Same result? |
| --- | --- | --- | --- |
| October count | Index-only scan of validations_plain using its primary-key index and the October timestamp range | validations_oct only | Yes — 40,889 |
| Ticket 100 history | Sequential scan of validations_plain, filter on ticket_id, then sort by timestamp and ID | validations_sep, validations_oct, and validations_nov | Yes — 12 rows; different_ticket_history_rows = 0 |

Would you choose monthly partitions for reporting, ticket support, or monthly retention? Refer to the plans.
