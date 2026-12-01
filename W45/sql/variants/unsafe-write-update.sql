-- The counter increment uses the current row value. The CHECK rejects an
-- increment beyond capacity; there is no capacity condition in the WHERE clause.
\if :can_book
UPDATE lab09.trips
SET reserved_seats = reserved_seats + 1
WHERE id = :'trip_id';

INSERT INTO lab09.bookings (request_id, passenger_id, trip_id)
VALUES (:'request_id', :'passenger_id', :'trip_id')
RETURNING id;
\else
\echo The read found no available seat. No booking was written.
\endif
