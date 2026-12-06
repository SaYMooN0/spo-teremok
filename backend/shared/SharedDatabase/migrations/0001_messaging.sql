CREATE TABLE outbox (
    id uuid PRIMARY KEY, type text NOT NULL, version integer NOT NULL,
    aggregate_id uuid NOT NULL, payload jsonb NOT NULL, occurred_at timestamptz NOT NULL,
    correlation_id text NOT NULL, published_at timestamptz, attempts integer NOT NULL DEFAULT 0,
    next_attempt_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_outbox_pending ON outbox(next_attempt_at, occurred_at) WHERE published_at IS NULL;
CREATE TABLE inbox (
    consumer text NOT NULL, event_id uuid NOT NULL, processed_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (consumer, event_id)
);
CREATE INDEX ix_outbox_aggregate_pending ON outbox(aggregate_id,occurred_at,id) WHERE published_at IS NULL;
