const m = db.getSiblingDB("mobility");

const original = m.journey_search.findOne({
    _id: "LAB05:A",
});

const growth = {
    ...original,
    _id: "LAB05:GROWTH",
};

growth.departures = Array.from({ length: 1000 }, (_, i) => ({
    ...original.departures[0],
    tripId: `LAB05-GROWTH-${i}`,
}));

m.journey_search.deleteOne({ _id: "LAB05:GROWTH" });

// TODO: insert growth into journey_search.
m.journey_search.insertOne(growth);

printjson(
    m.journey_search.aggregate([
        {
            $match: {
                _id: "LAB05:GROWTH",
            },
        },
        {
            $project: {
                _id: 0,
                bytes: {
                    $bsonSize: "$$ROOT",
                },
                departures: {
                    $size: "$departures",
                },
            },
        },
    ]).toArray(),
);

/**
 * 100 Departures output:
 * bytes: 12307,
 * departures: 100
 * 
 * 1000 Departures output:
 * bytes: 123007,
 * departures: 1000
 * 
 * How to limit the growth?
 * I would split them up by date so that each day is a new document.
 * That would limit the size of each document to only store departures for a single day,
 * but a busy day might still end up with a lot of departures,
 * so you could also limit the maximum number of departures per document to a certain number.
 */
