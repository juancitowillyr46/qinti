-- RLS of public.order_status_history (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent reads and adds only the status changes of the business of the message (current_tenant_id); without it, zero rows.
-- It is a log: app_agent neither changes nor deletes it.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.order_status_history enable row level security;
grant select, insert on table public.order_status_history to app_agent;

drop policy if exists order_status_history_select on public.order_status_history;
create policy order_status_history_select on public.order_status_history for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));

drop policy if exists order_status_history_insert on public.order_status_history;
create policy order_status_history_insert on public.order_status_history for insert to app_agent
  with check (tenant_id = (select public.current_tenant_id()));
