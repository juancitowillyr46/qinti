-- Business of the message being processed (barrier B5, docs/security.md 4), read by every RLS policy.
-- The API sets app.tenant_id on each connection it opens and clears it when the connection closes (RlsSessionInterceptor).
-- Without it the result is null and the policies return zero rows: it fails closed.
-- Empty search_path: nothing can shadow pg_catalog's functions.

create or replace function public.current_tenant_id()
returns uuid
language sql
stable
set search_path = ''
as $$
  select nullif(pg_catalog.current_setting('app.tenant_id', true), '')::uuid
$$;

revoke all on function public.current_tenant_id() from public, anon, authenticated, service_role;
grant execute on function public.current_tenant_id() to app_agent;
