CREATE TABLE take_selections (
    owner_id uuid NOT NULL,
    fragment_id uuid NOT NULL,
    take_id uuid NOT NULL UNIQUE REFERENCES takes(id) ON DELETE CASCADE,
    PRIMARY KEY (owner_id, fragment_id)
);
