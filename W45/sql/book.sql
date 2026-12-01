-- Your implementation goes here. Run `bash /lab/run.sh load` after editing.
-- The function runs in the caller's transaction; do not COMMIT inside it.
CREATE OR REPLACE FUNCTION lab09.book(
    p_request_id text,
    p_passenger_id text,
    p_trip_id text
)
RETURNS bigint
LANGUAGE plpgsql
AS $$
DECLARE
    v_booking_id bigint;
    v_existing_passenger_id text;
    v_existing_trip_id text;
    v_updated_trip_id text;
BEGIN
    SELECT id, passenger_id, trip_id
    INTO v_booking_id, v_existing_passenger_id, v_existing_trip_id
    FROM lab09.bookings
    WHERE request_id = p_request_id;

    IF FOUND THEN
        IF v_existing_passenger_id IS DISTINCT FROM p_passenger_id
           OR v_existing_trip_id IS DISTINCT FROM p_trip_id THEN
            RAISE EXCEPTION 'Request ID % is already used for a different booking',
                p_request_id;
        END IF;
        RETURN v_booking_id;
    END IF;

    BEGIN
        UPDATE lab09.trips
        SET reserved_seats = reserved_seats + 1
        WHERE id = p_trip_id
          AND status = 'Scheduled'
          AND reserved_seats < capacity
        RETURNING id INTO v_updated_trip_id;

        IF NOT FOUND THEN
            SELECT id, passenger_id, trip_id
            INTO v_booking_id, v_existing_passenger_id, v_existing_trip_id
            FROM lab09.bookings
            WHERE request_id = p_request_id;

            IF FOUND THEN
                IF v_existing_passenger_id IS DISTINCT FROM p_passenger_id
                   OR v_existing_trip_id IS DISTINCT FROM p_trip_id THEN
                    RAISE EXCEPTION 'Request ID % is already used for a different booking',
                        p_request_id;
                END IF;
                RETURN v_booking_id;
            END IF;

            RAISE EXCEPTION 'No available seat for trip %', p_trip_id;
        END IF;

        INSERT INTO lab09.bookings (request_id, passenger_id, trip_id)
        VALUES (p_request_id, p_passenger_id, p_trip_id)
        RETURNING id INTO v_booking_id;

        RETURN v_booking_id;
    EXCEPTION WHEN unique_violation THEN
        SELECT id, passenger_id, trip_id
        INTO v_booking_id, v_existing_passenger_id, v_existing_trip_id
        FROM lab09.bookings
        WHERE request_id = p_request_id;

        IF NOT FOUND THEN
            RAISE;
        END IF;

        IF v_existing_passenger_id IS DISTINCT FROM p_passenger_id
           OR v_existing_trip_id IS DISTINCT FROM p_trip_id THEN
            RAISE EXCEPTION 'Request ID % is already used for a different booking',
                p_request_id;
        END IF;

        RETURN v_booking_id;
    END;
END;
$$;
