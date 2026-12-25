-- RLS of public.payment_methods (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent sees only the payment methods of the business of the message (current_tenant_id); without it, zero rows.
-- In v0.1 the payment methods are loaded with the seed: app_agent only reads.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.payment_methods enable row level security;
grant select on table public.payment_methods to app_agent;

drop policy if exists payment_methods_select on public.payment_methods;
create policy payment_methods_select on public.payment_methods for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));
