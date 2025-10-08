CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;
CREATE TABLE outbox_messages (
    id uuid NOT NULL DEFAULT (uuidv7()),
    type character varying(255) NOT NULL,
    content jsonb NOT NULL,
    occurred_on_utc timestamp with time zone NOT NULL,
    processed_on_utc timestamp with time zone,
    error text,
    CONSTRAINT "PK_outbox_messages" PRIMARY KEY (id)
);

CREATE INDEX idx_outbox_messages_unprocessed ON outbox_messages (occurred_on_utc, processed_on_utc) INCLUDE (id, type, content) WHERE "processed_on_utc" IS NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251002081325_CreateOutboxMessages', '9.0.9');

COMMIT;

