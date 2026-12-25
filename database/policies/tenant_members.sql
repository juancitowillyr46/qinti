-- RLS of public.tenant_members (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent sees only the members of the business of the message (current_tenant_id); without it, zero rows.
-- In v0.1 the members are loaded with the seed: app_agent only reads.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.tenant_members enable row level security;
grant select on table public.tenant_members to app_agent;

drop policy if exists tenant_members_select on public.tenant_members;
create policy tenant_members_select on public.tenant_members for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));
