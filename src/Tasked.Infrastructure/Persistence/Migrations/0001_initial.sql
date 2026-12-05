-- 0001_initial: users and tasks (technical-requirements.md § 4.1)
CREATE TABLE users (
    id               uuid         PRIMARY KEY,
    email            varchar(254) NOT NULL,
    normalized_email varchar(254) NOT NULL UNIQUE,
    display_name     varchar(100) NOT NULL,
    password_hash    text         NOT NULL,
    created_at       timestamptz  NOT NULL
);

CREATE TABLE tasks (
    id           uuid          PRIMARY KEY,
    owner_id     uuid          NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    title        varchar(200)  NOT NULL,
    description  varchar(2000) NULL,
    status       varchar(20)   NOT NULL CHECK (status IN ('notStarted', 'inProgress', 'completed')),
    due_date     date          NOT NULL,
    created_at   timestamptz   NOT NULL,
    updated_at   timestamptz   NOT NULL,
    version      integer       NOT NULL DEFAULT 1
);

CREATE INDEX ix_tasks_owner_due ON tasks (owner_id, due_date);
