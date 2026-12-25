-- RLS of public.messages (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent reads and writes only the messages of the business being served (current_tenant_id); without it, zero rows.
-- Nothing deletes them: app_agent has no delete.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.messages enable row level security;
grant select, insert, update on table public.messages to app_agent;

drop policy if exists messages_select on public.messages;
create policy messages_select on public.messages for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));

drop policy if exists messages_insert on public.messages;
create policy messages_insert on public.messages for insert to app_agent
  with check (tenant_id = (select public.current_tenant_id()));

drop policy if exists messages_update on public.messages;
create policy messages_update on public.messages for update to app_agent
  using (tenant_id = (select public.current_tenant_id()))
  with check (tenant_id = (select public.current_tenant_id()));
