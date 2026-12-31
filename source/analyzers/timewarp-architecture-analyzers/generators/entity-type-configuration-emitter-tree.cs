#region Purpose
// Serialize PostgreSQL hierarchy writes and validate each resulting path.
#endregion

#region Design
// EF indents every line in idempotent scripts. Keep function bodies on one line for exact catalog checks.
// A statement trigger updates a common row before any folder row lock. A waiting writer
// sees committed ancestry in the volatile AFTER trigger at Read Committed. A stale snapshot
// at stronger isolation fails the mutex update. UNION terminates even on cyclic batch inserts.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static partial class EntityTypeConfigurationEmitter
{
  private static string TreeGuardSql(DomainClass folderDomainClass, string? defaultSchema = null)
  {
    string name = folderDomainClass.Table ?? folderDomainClass.Name;
    string table = Qualify(folderDomainClass.Schema ?? defaultSchema, name);
    string mutex = Qualify(folderDomainClass.Schema ?? defaultSchema, name + "_ownership_mutex");
    string serialize = Qualify(folderDomainClass.Schema ?? defaultSchema, name + "_serialize_ownership");
    string validate = Qualify(folderDomainClass.Schema ?? defaultSchema, name + "_validate_path");
    return $$"""
      CREATE TABLE IF NOT EXISTS {{mutex}} (singleton boolean PRIMARY KEY CHECK (singleton));
      INSERT INTO {{mutex}} VALUES (TRUE) ON CONFLICT DO NOTHING;
      CREATE OR REPLACE FUNCTION {{serialize}}() RETURNS trigger LANGUAGE plpgsql SET lock_timeout = '5s' AS $fn$
      BEGIN
        UPDATE {{mutex}} SET singleton = TRUE WHERE singleton;
        IF NOT FOUND THEN RAISE EXCEPTION 'ownership mutex missing'; END IF;
        RETURN NULL;
      END; $fn$;
      DROP TRIGGER IF EXISTS serialize_ownership ON {{table}};
      CREATE TRIGGER serialize_ownership BEFORE INSERT OR UPDATE OR DELETE ON {{table}}
        FOR EACH STATEMENT EXECUTE FUNCTION {{serialize}}();
      CREATE OR REPLACE FUNCTION {{validate}}() RETURNS trigger LANGUAGE plpgsql AS $fn$
      BEGIN
        IF NOT EXISTS (
          WITH RECURSIVE path AS (
            SELECT "Id", "ParentId" FROM {{table}} WHERE "Id" = NEW."Id"
            UNION
            SELECT p."Id", p."ParentId" FROM {{table}} p JOIN path ON p."Id" = path."ParentId"
          )
          SELECT 1 FROM path WHERE "ParentId" IS NULL
        ) THEN RAISE EXCEPTION 'ownership path has no root' USING ERRCODE = '23514'; END IF;
        RETURN NULL;
      END; $fn$;
      DROP TRIGGER IF EXISTS validate_path ON {{table}};
      CREATE TRIGGER validate_path AFTER INSERT OR UPDATE ON {{table}}
        FOR EACH ROW EXECUTE FUNCTION {{validate}}();
      """.Replace("\r", "", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
  }
}
