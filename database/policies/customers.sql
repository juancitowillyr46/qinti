-- RLS of public.customers (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent reads and writes only the customers of the business of the message (current_tenant_id); without it, zero rows.
-- Nothing deletes them: app_agent has no delete.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.customers enable row level security;
grant select, insert, update on table public.customers to app_agent;

drop policy if exists customers_select on public.customers;
create policy customers_select on public.customers for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));

drop policy if exists customers_insert on public.customers;
create policy customers_insert on public.customers for insert to app_agent
  with check (tenant_id = (select public.current_tenant_id()));

drop policy if exists customers_update on public.customers;
create policy customers_update on public.customers for update to app_agent
  using (tenant_id = (select public.current_tenant_id()))
  with check (tenant_id = (select public.current_tenant_id()));
