-- RLS of public.channels (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent sees only the channels of the business of the message (current_tenant_id); without it, zero rows.
-- Before the business is known, a channel is found only with resolve_channel. In v0.1 the channels are loaded with the seed: app_agent only reads.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.channels enable row level security;
grant select on table public.channels to app_agent;

drop policy if exists channels_select on public.channels;
create policy channels_select on public.channels for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));
