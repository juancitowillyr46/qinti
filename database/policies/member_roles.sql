-- RLS of public.member_roles (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent sees only the roles of the members of the business of the message (current_tenant_id); without it, zero rows.
-- In v0.1 the roles are loaded with the seed: app_agent only reads.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.member_roles enable row level security;
grant select on table public.member_roles to app_agent;

drop policy if exists member_roles_select on public.member_roles;
create policy member_roles_select on public.member_roles for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));
