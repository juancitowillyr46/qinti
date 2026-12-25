-- RLS of public.order_items (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent reads and adds only the dishes of the orders of the business of the message (current_tenant_id); without it, zero rows.
-- They are copies of the moment of the order: app_agent neither changes nor deletes them.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.order_items enable row level security;
grant select, insert on table public.order_items to app_agent;

drop policy if exists order_items_select on public.order_items;
create policy order_items_select on public.order_items for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));

drop policy if exists order_items_insert on public.order_items;
create policy order_items_insert on public.order_items for insert to app_agent
  with check (tenant_id = (select public.current_tenant_id()));
