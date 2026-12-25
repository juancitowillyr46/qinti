-- RLS of public.menu_offer_options (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent sees only the options of the business of the message (current_tenant_id); without it, zero rows.
-- In v0.1 the menu is loaded with the seed: app_agent only reads.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.menu_offer_options enable row level security;
grant select on table public.menu_offer_options to app_agent;

drop policy if exists menu_offer_options_select on public.menu_offer_options;
create policy menu_offer_options_select on public.menu_offer_options for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));
