-- RLS of public.tenants (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent sees only the business of the message (current_tenant_id); without it, zero rows.
-- In v0.1 the businesses are loaded with the seed: app_agent only reads.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.tenants enable row level security;
grant select on table public.tenants to app_agent;

drop policy if exists tenants_select on public.tenants;
create policy tenants_select on public.tenants for select to app_agent
  using (id = (select public.current_tenant_id()));
