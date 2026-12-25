-- RLS of public.payment_receipts (barrier B5, docs/security.md 4). Re-runnable.
-- app_agent reads and adds only the receipts of the business of the message (current_tenant_id); without it, zero rows.
-- A receipt is kept as it came: app_agent neither changes nor deletes it.
-- anon and authenticated (Supabase's Data API) have no policy and no privilege: they see nothing.

alter table public.payment_receipts enable row level security;
grant select, insert on table public.payment_receipts to app_agent;

drop policy if exists payment_receipts_select on public.payment_receipts;
create policy payment_receipts_select on public.payment_receipts for select to app_agent
  using (tenant_id = (select public.current_tenant_id()));

drop policy if exists payment_receipts_insert on public.payment_receipts;
create policy payment_receipts_insert on public.payment_receipts for insert to app_agent
  with check (tenant_id = (select public.current_tenant_id()));
