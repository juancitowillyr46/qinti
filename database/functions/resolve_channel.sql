-- Barrier B1 (docs/security.md 2 and 3): the only read allowed before the business is known.
-- It turns the channel that received a message into its business: at most one row, never a list, and only the
-- business, the channel and their statuses. security definer (owned by the migrations user, which RLS does not limit),
-- because app_agent sees no channel until app.tenant_id is set.
-- The kind is part of the key: the simulator asks only for SIMULATOR, so it never reaches a business's real WhatsApp.
-- A test channel's external id is its own id (ck_channels_simulator_external_id), and it has no WABA.
-- A WhatsApp channel must also match the WABA of Meta's signed notification (steps 3 and 4).
-- Empty search_path: every object is qualified.
-- Until hito 9 it took no WABA: that version is dropped first, because the new one is another function.

drop function if exists public.resolve_channel(text, text);

create or replace function public.resolve_channel(p_kind text, p_external_id text, p_waba_id text)
returns table (tenant_id uuid, channel_id uuid, channel_status text, tenant_status text)
language sql
stable
security definer
set search_path = ''
as $$
  select c.tenant_id, c.id, c.status, t.status
  from public.channels c
  join public.tenants t on t.id = c.tenant_id
  where c.kind = p_kind and c.external_id = p_external_id and c.waba_id is not distinct from p_waba_id
$$;

revoke all on function public.resolve_channel(text, text, text) from public, anon, authenticated, service_role;
grant execute on function public.resolve_channel(text, text, text) to app_agent;
