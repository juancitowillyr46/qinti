-- The worker's recovery after a restart (docs/architecture.md 5): which conversations still have messages to answer.
-- Like resolve_channel, it reads before the business is known, so it is security definer (owned by the migrations
-- user, which RLS does not limit) and returns only ids: the business and the conversation, never a message.
-- The worker then opens each business as usual, and RLS limits everything it reads.
-- Empty search_path: every object is qualified.

create or replace function public.list_pending_conversations()
returns table (tenant_id uuid, conversation_id uuid)
language sql
stable
security definer
set search_path = ''
as $$
  select distinct m.tenant_id, m.conversation_id
  from public.messages m
  where m.direction = 'IN' and m.status = 'PENDING'
$$;

revoke all on function public.list_pending_conversations() from public, anon, authenticated, service_role;
grant execute on function public.list_pending_conversations() to app_agent;
