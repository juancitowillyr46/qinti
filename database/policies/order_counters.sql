-- RLS of public.order_counters (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent reads, creates and advances only the counter of the business of the message (current_tenant_id); without it, zero rows.
-- Nothing deletes it: the numbers of a day are never given again.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.order_counters enable row level security;
grant select, insert, update on table public.order_counters to app_agent;

drop policy if exists order_counters_select on public.order_counters;
create policy order_counters_select on public.order_counters for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));

drop policy if exists order_counters_insert on public.order_counters;
create policy order_counters_insert on public.order_counters for insert to app_agent
  with check (tenant_id = (select public.current_tenant_id()));

drop policy if exists order_counters_update on public.order_counters;
create policy order_counters_update on public.order_counters for update to app_agent
  using (tenant_id = (select public.current_tenant_id()))
  with check (tenant_id = (select public.current_tenant_id()));
