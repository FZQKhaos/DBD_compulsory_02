const m = db.getSiblingDB("mobility");

const start = ISODate("2026-10-02T06:00:00Z");
const end = ISODate("2026-10-02T07:00:00Z");

const query = {
    cityId: "CPH",
    fromStopId: "STOP-NORREPORT",
    toStopId: "STOP-AIRPORT",
    departures: {
        $elemMatch:{
            status: "Scheduled",
            departureUtc: { $gte: start, $lt: end },
        },
    },
};

printjson(m.journey_search.find(query).toArray());

/** Before the "Fix the query" section
 * const query = {
 *     cityId: "CPH",
 *     fromStopId: "STOP-NORREPORT",
 *     toStopId: "STOP-AIRPORT",
 *     "departures.status": "Scheduled",
 *
 *     // TODO: add departures.departureUtc as a separate condition.
 *     "departures.departureUtc": { $gte: start, $lt: end },
 * };
 */

/**
 * Before the "Fix the query" section the query matched document B,
 * because all query conditions have to match "somewhere" in the document,
 * but not necessarily in the same array.
 * The fix was to use $elemMatch to ensure that all conditions on the departures array
 */