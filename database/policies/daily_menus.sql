-- RLS of public.daily_menus (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent sees only the menus of the business of the message (current_tenant_id); without it, zero rows.
-- In v0.1 the menu is loaded with the seed: app_agent only reads.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.daily_menus enable row level security;
grant select on table public.daily_menus to app_agent;

drop policy if exists daily_menus_select on public.daily_menus;
create policy daily_menus_select on public.daily_menus for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));
