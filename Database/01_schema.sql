-- Игровая схема. Связь с AspNetUsers добавляется после установки Identity.
CREATE TABLE players (
    user_id text PRIMARY KEY CHECK (btrim(user_id) <> ''),
    total_xp numeric(14,2) NOT NULL DEFAULT 0 CHECK (total_xp >= 0),
    balance numeric(14,2) NOT NULL DEFAULT 0 CHECK (balance >= 0),
    version bigint NOT NULL DEFAULT 0 CHECK (version >= 0)
);

CREATE TABLE rivers (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name varchar(80) NOT NULL CHECK (btrim(name) <> ''),
    description text NOT NULL,
    image_key text NOT NULL,
    required_level int NOT NULL CHECK (required_level >= 0),
    water_line numeric(6,5) NOT NULL CHECK (water_line BETWEEN 0 AND 1),
    is_active boolean NOT NULL DEFAULT true
);
CREATE UNIQUE INDEX river_name ON rivers (lower(btrim(name)));

CREATE TABLE fish_species (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name varchar(80) NOT NULL CHECK (btrim(name) <> ''),
    description text NOT NULL,
    image_key text NOT NULL,
    min_g int NOT NULL,
    max_g int NOT NULL,
    qualifying_g int NOT NULL,
    trophy_g int NOT NULL,
    xp_rate numeric(12,6) NOT NULL CHECK (xp_rate >= 0),
    money_rate numeric(12,6) NOT NULL CHECK (money_rate >= 0),
    difficulty numeric(6,3) NOT NULL DEFAULT 1 CHECK (difficulty > 0),
    CHECK (min_g > 0 AND min_g < max_g AND min_g <= qualifying_g
           AND qualifying_g <= trophy_g AND trophy_g <= max_g)
);
CREATE UNIQUE INDEX species_name ON fish_species (lower(btrim(name)));

CREATE TABLE river_fish (
    river_id int REFERENCES rivers,
    fish_id int REFERENCES fish_species,
    population int NOT NULL CHECK (population > 0),
    PRIMARY KEY (river_id, fish_id)
);
CREATE INDEX species_rivers ON river_fish (fish_id);

CREATE TABLE items (
    id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    kind text NOT NULL CHECK (kind IN ('Bait','Rod','Float')),
    name varchar(80) NOT NULL CHECK (btrim(name) <> ''),
    description text NOT NULL,
    image_key text NOT NULL,
    price numeric(14,2) NOT NULL CHECK (price >= 0),
    pack_size int NOT NULL CHECK (pack_size > 0),
    initial_qty int NOT NULL DEFAULT 0 CHECK (initial_qty >= 0),
    required_level int NOT NULL DEFAULT 0 CHECK (required_level >= 0),
    CHECK (kind = 'Bait' OR (pack_size = 1 AND initial_qty <= 1))
);
CREATE UNIQUE INDEX item_name ON items (kind, lower(btrim(name)));

CREATE TABLE bait_preferences (
    fish_id int REFERENCES fish_species,
    bait_id int REFERENCES items,
    affinity int NOT NULL CHECK (affinity BETWEEN 0 AND 100),
    PRIMARY KEY (fish_id, bait_id)
);
CREATE INDEX bait_species ON bait_preferences (bait_id);

CREATE TABLE inventory (
    player_id text REFERENCES players,
    item_id int REFERENCES items,
    quantity int NOT NULL CHECK (quantity >= 0),
    PRIMARY KEY (player_id, item_id)
);
CREATE INDEX inventory_items ON inventory (item_id);

CREATE TABLE fishing_attempts (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    player_id text NOT NULL REFERENCES players,
    river_id int NOT NULL,
    fish_id int NOT NULL,
    FOREIGN KEY (river_id, fish_id) REFERENCES river_fish,
    rod_id int NOT NULL REFERENCES items,
    float_id int NOT NULL REFERENCES items,
    bait_id int NOT NULL REFERENCES items,
    weight_g int NOT NULL CHECK (weight_g > 0),
    state text NOT NULL CHECK (state IN
        ('Waiting','Reeling','PendingChoice','Completed','Cancelled','Missed','Escaped')),
    started_at timestamptz NOT NULL DEFAULT now(),
    bite_at timestamptz NOT NULL,
    hook_deadline timestamptz NOT NULL,
    last_at timestamptz NOT NULL DEFAULT now(),
    reeling boolean NOT NULL DEFAULT false,
    distance numeric(8,7) NOT NULL DEFAULT 1 CHECK (distance BETWEEN 0 AND 1),
    tension numeric(8,7) NOT NULL DEFAULT 0 CHECK (tension BETWEEN 0 AND 1),
    sequence bigint NOT NULL DEFAULT 0 CHECK (sequence >= 0),
    CHECK (started_at <= bite_at AND bite_at < hook_deadline AND last_at >= started_at)
);
CREATE UNIQUE INDEX one_active_attempt ON fishing_attempts (player_id)
    WHERE state IN ('Waiting','Reeling','PendingChoice');
CREATE INDEX player_records ON fishing_attempts (player_id, fish_id, weight_g DESC);

CREATE TABLE catches (
    attempt_id uuid PRIMARY KEY REFERENCES fishing_attempts,
    caught_at timestamptz NOT NULL DEFAULT now(),
    base_xp numeric(14,2) NOT NULL CHECK (base_xp >= 0),
    sale_value numeric(14,2) NOT NULL CHECK (sale_value >= 0),
    is_trophy boolean NOT NULL,
    decision text CHECK (decision IN ('Sell','Release'))
);
CREATE INDEX catch_history ON catches (caught_at DESC);
