-- =============================================================
-- Mindmaster: tables
-- Run once per branch (Neon SQL Editor, check the branch first!)
-- Order matters: a table can only reference tables created above it.
-- =============================================================

BEGIN;

-- -------------------------------------------------------------
-- Spelare
-- ("user" is a reserved word in PostgreSQL, so the table is called player)
-- -------------------------------------------------------------
CREATE TABLE player (
    id            integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    username      varchar(30) NOT NULL UNIQUE,
    password_hash text        NOT NULL,

    CONSTRAINT username_not_blank CHECK (length(trim(username)) >= 3)
);

-- -------------------------------------------------------------
-- Färg (lookup table)
-- -------------------------------------------------------------
CREATE TABLE color (
    id   integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name varchar(30) NOT NULL UNIQUE,
    hex  char(7)     NOT NULL UNIQUE,

    CONSTRAINT hex_format CHECK (hex ~ '^#[0-9A-Fa-f]{6}$')
);

-- -------------------------------------------------------------
-- Match
-- Skapar (creator) is required, Ansluter (opponent) is empty until
-- someone joins the lobby. Deleting an account deletes its matches.
-- -------------------------------------------------------------
CREATE TABLE match (
    id          integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    status      varchar(10) NOT NULL DEFAULT 'waiting',
    max_guesses smallint    NOT NULL,
    created_at  timestamptz NOT NULL DEFAULT now(),
    creator_id  integer     NOT NULL REFERENCES player(id) ON DELETE CASCADE,
    opponent_id integer              REFERENCES player(id) ON DELETE CASCADE,
    joined_at   timestamptz,

    CONSTRAINT match_status_valid    CHECK (status IN ('waiting', 'active', 'finished')),
    CONSTRAINT max_guesses_positive  CHECK (max_guesses BETWEEN 1 AND 20),
    -- a player cannot join their own match
    CONSTRAINT not_own_match         CHECK (opponent_id <> creator_id),
    -- opponent and join time are set together, or not at all
    CONSTRAINT opponent_has_join_time CHECK ((opponent_id IS NULL) = (joined_at IS NULL)),
    -- an open lobby has no opponent; a running or finished match has one
    CONSTRAINT opponent_matches_status CHECK (
        (status = 'waiting' AND opponent_id IS NULL) OR
        (status <> 'waiting' AND opponent_id IS NOT NULL)
    )
);

-- -------------------------------------------------------------
-- Omgång
-- Two rounds per match. Roles are given by round_number:
--   round 1: creator = codemaker, opponent = codebreaker
--   round 2: opponent = codemaker, creator = codebreaker
-- (see the view round_roles at the bottom)
-- -------------------------------------------------------------
CREATE TABLE round (
    id           integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    match_id     integer     NOT NULL REFERENCES match(id) ON DELETE CASCADE,
    round_number smallint    NOT NULL,
    status       varchar(25) NOT NULL DEFAULT 'waiting_for_code',

    CONSTRAINT round_number_valid CHECK (round_number IN (1, 2)),
    CONSTRAINT round_status_valid CHECK (status IN (
        'waiting_for_code', 'waiting_for_guess', 'waiting_for_correction', 'finished'
    )),
    -- a match cannot have two "round 1"
    CONSTRAINT one_round_per_number UNIQUE (match_id, round_number)
);

-- -------------------------------------------------------------
-- Hemlig kod (m:n between round and color, with Position)
-- A position in a code can only have one color.
-- -------------------------------------------------------------
CREATE TABLE secret_code (
    round_id integer  NOT NULL REFERENCES round(id) ON DELETE CASCADE,
    position smallint NOT NULL,
    color_id integer  NOT NULL REFERENCES color(id),

    PRIMARY KEY (round_id, position),
    CONSTRAINT secret_position_valid CHECK (position BETWEEN 1 AND 4)
);

-- -------------------------------------------------------------
-- Gissning
-- correct_position / correct_color are empty (NULL) until the
-- codemaker has corrected the guess.
--   correct_position = right color, right place
--   correct_color    = right color, wrong place
-- -------------------------------------------------------------
CREATE TABLE guess (
    id               integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    round_id         integer  NOT NULL REFERENCES round(id) ON DELETE CASCADE,
    guess_number     smallint NOT NULL,
    correct_position smallint,
    correct_color    smallint,

    CONSTRAINT guess_number_positive CHECK (guess_number >= 1),
    CONSTRAINT one_guess_per_number  UNIQUE (round_id, guess_number),
    -- both correction values are set together, or not at all
    CONSTRAINT correction_complete   CHECK ((correct_position IS NULL) = (correct_color IS NULL)),
    CONSTRAINT correction_in_range   CHECK (
        correct_position BETWEEN 0 AND 4 AND
        correct_color    BETWEEN 0 AND 4 AND
        correct_position + correct_color <= 4
    )
);

-- -------------------------------------------------------------
-- Innehåller (m:n between guess and color, with Position)
-- -------------------------------------------------------------
CREATE TABLE guess_color (
    guess_id integer  NOT NULL REFERENCES guess(id) ON DELETE CASCADE,
    position smallint NOT NULL,
    color_id integer  NOT NULL REFERENCES color(id),

    PRIMARY KEY (guess_id, position),
    CONSTRAINT guess_position_valid CHECK (position BETWEEN 1 AND 4)
);

-- -------------------------------------------------------------
-- View: who is codemaker / codebreaker in each round
-- -------------------------------------------------------------
CREATE VIEW round_roles AS
SELECT
    r.id           AS round_id,
    r.match_id,
    r.round_number,
    r.status,
    CASE WHEN r.round_number = 1 THEN m.creator_id  ELSE m.opponent_id END AS codemaker_id,
    CASE WHEN r.round_number = 1 THEN m.opponent_id ELSE m.creator_id  END AS codebreaker_id
FROM round r
JOIN match m ON m.id = r.match_id;

COMMIT;
