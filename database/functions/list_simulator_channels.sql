-- The simulator's phones (docs/architecture.md 8, GET /api/v1/simulator/channels): the active test channels of active
-- businesses. Like resolve_channel, it reads before the business is known, so it is security definer (owned by the
-- migrations user, which RLS does not limit) and returns only ids, and only of SIMULATOR channels: never a business's
-- real WhatsApp. The API then opens each business as usual, and RLS limits everything it reads.
-- Empty search_path: every object is qualified.

create or replace function public.list_simulator_channels()
returns table (tenant_id uuid, channel_id uuid)
language sql
stable
security definer
set search_path = ''
as $$
  select c.tenant_id, c.id
  from public.channels c
  join public.tenants t on t.id = c.tenant_id
  where c.kind = 'SIMULATOR' and c.status = 'ACTIVE' and t.status = 'ACTIVE'
  order by c.tenant_id, c.id
$$;

revoke all on function public.list_simulator_channels() from public, anon, authenticated, service_role;
grant execute on function public.list_simulator_channels() to app_agent;
