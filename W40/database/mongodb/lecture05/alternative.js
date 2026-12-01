const m = db.getSiblingDB("mobility");

if (!m.getCollectionNames().includes("journey_search_by_trip")) {
    m.createCollection("journey_search_by_trip");
} else {
    m.journey_search_by_trip.deleteMany({
        $or: [
            { _id: /^LAB05:/ },
            { tripId: /^LAB05-/ },
        ],
    });
}

const journeys = m.journey_search.find({ _id: /^LAB05:/ }).toArray();

for (const journey of journeys) {
    for (const departure of journey.departures) {
        // TODO: build one document
        // from journey + departure.
        const doc = {
            _id: `${journey.cityId}:${journey.routeId}:${journey.fromStopId}:${journey.toStopId}:${departure.tripId}`,
            cityId: journey.cityId,
            routeId: journey.routeId,
            fromStopId: journey.fromStopId,
            toStopId: journey.toStopId,
            tripId: departure.tripId,
            departureUtc: departure.departureUtc,
            arrivalUtc: departure.arrivalUtc,
            status: departure.status,
            availableSeats: departure.availableSeats,
            price: journey.price,
            currency: journey.currency,
            schemaVersion: journey.schemaVersion,
        }
        m.journey_search_by_trip.insertOne(doc);
    }
}
