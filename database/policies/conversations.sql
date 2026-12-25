-- RLS of public.conversations (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent reads and writes only the conversations of the business of the message (current_tenant_id); without it, zero rows.
-- Nothing deletes them: app_agent has no delete.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.conversations enable row level security;
grant select, insert, update on table public.conversations to app_agent;

drop policy if exists conversations_select on public.conversations;
create policy conversations_select on public.conversations for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));

drop policy if exists conversations_insert on public.conversations;
create policy conversations_insert on public.conversations for insert to app_agent
  with check (tenant_id = (select public.current_tenant_id()));

drop policy if exists conversations_update on public.conversations;
create policy conversations_update on public.conversations for update to app_agent
  using (tenant_id = (select public.current_tenant_id()))
  with check (tenant_id = (select public.current_tenant_id()));
