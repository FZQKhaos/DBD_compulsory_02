const m = db.getSiblingDB("mobility");

// Test 1
const badDate = m.journey_search.findOne({ _id: "LAB05:A" });
badDate._id = "LAB05:B:BAD";
badDate.departures[0].departureUtc = "2026-10-02T06:20:00Z";

try {
    print("Test 1");
    m.journey_search.insertOne(badDate);
} catch (e) {
    print("Error code: " + e.code);
    print("Error message: " + e.errmsg);
}

// Test 2
const badSeating = m.journey_search.findOne({ _id: "LAB05:A" });
badSeating._id = "LAB05:B:BAD";
badSeating.departures[0].availableSeats = NumberInt(-1);

try {
    print("Test 2");
    m.journey_search.insertOne(badSeating);
} catch (e) {
    print("Error code: " + e.code);
    print("Error message: " + e.errmsg);
}