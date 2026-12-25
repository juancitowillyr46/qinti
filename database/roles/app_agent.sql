-- Role the agent connects with (docs/security.md 4): never postgres or service_role, and without bypassrls.
-- Idempotent. It runs inside the first migration because the policies name it.
-- The password does not live here: it is set apart, from a secret (locally, scripts/db-reset.mjs).
-- What app_agent may read or write is granted table by table, next to each table's policies (database/policies/).

do $$
begin
  if not exists (select from pg_roles where rolname = 'app_agent') then
    create role app_agent login noinherit nobypassrls nosuperuser nocreatedb nocreaterole;
  end if;
end
$$;

grant usage on schema public to app_agent;
