-- RLS of public.tool_calls (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent reads and adds only the calls to the functions of the business of the message (current_tenant_id); without it, zero rows.
-- It is a log: app_agent neither changes nor deletes it.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.tool_calls enable row level security;
grant select, insert on table public.tool_calls to app_agent;

drop policy if exists tool_calls_select on public.tool_calls;
create policy tool_calls_select on public.tool_calls for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));

drop policy if exists tool_calls_insert on public.tool_calls;
create policy tool_calls_insert on public.tool_calls for insert to app_agent
  with check (tenant_id = (select public.current_tenant_id()));
