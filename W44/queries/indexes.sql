-- Write your experimental DROP INDEX and CREATE INDEX statements here.
-- Test one candidate at a time. Drop only indexes you created for this experiment.
-- The primary-key index is part of the starting schema and must stay.

DROP INDEX IF EXISTS lab08.trips_route_id_idx;

CREATE INDEX trips_route_departure_scheduled_idx
  ON lab08.trips (route_id, scheduled_departure_utc)
  WHERE status = 'Scheduled';
