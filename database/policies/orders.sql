-- RLS of public.orders (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent reads, creates and changes only the orders of the business of the message (current_tenant_id); without it, zero rows.
-- Nothing deletes them: a cancelled order stays, for the close of the day.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.orders enable row level security;
grant select, insert, update on table public.orders to app_agent;

drop policy if exists orders_select on public.orders;
create policy orders_select on public.orders for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));

drop policy if exists orders_insert on public.orders;
create policy orders_insert on public.orders for insert to app_agent
  with check (tenant_id = (select public.current_tenant_id()));

drop policy if exists orders_update on public.orders;
create policy orders_update on public.orders for update to app_agent
  using (tenant_id = (select public.current_tenant_id()))
  with check (tenant_id = (select public.current_tenant_id()));
