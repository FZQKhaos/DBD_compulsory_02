const m = db.getSiblingDB("mobility");

printjson(
    m.journey_search.updateMany(
        {
            // Updates all documents with an _id starting with "LAB05:"
            _id: /^LAB05:/,
            
            // Only updates Document A
            // _id: "LAB05:A",
            
            //"departures.tripId": "LAB05-T-OK",
            
            cityId: "CPH",
            routeId: "LINE-M2",
        },
        {
            // Updates the status of the trip with tripId "LAB05-T-OK" to "Cancelled"
            // $set: {
            //     "departures.$[trip].status": "Cancelled",
            // },
            
            // Updates departure time
            // $set: {
            //     "departures.$[trip].departureUtc": new Date("2026-10-02T07:05:00Z"),
            //     "departures.$[trip].arrivalUtc": new Date("2026-10-02T07:25:00Z"),
            // }
            
            // Updates the price for documents belonging to cityId = CPH, routeId = LINE-M2
            $set: {
                "departures.$[trip].price": NumberDecimal("40.00"),
            }
        },
        {
            arrayFilters: [
                {
                    "trip.tripId": "LAB05-T-OK",
                },
            ],
        },
    ),
);
