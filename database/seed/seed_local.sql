-- Development seed. FICTITIOUS data only: the businesses, names, phone numbers and accounts are made up. Idempotent.
-- Loaded with the migrations user, which RLS does not limit; never with app_agent.
--
-- 10000000-…-0001 Comedor Doña Rosa (the demo's business):
--   Rosa (owner and admin), Luisa (cashier) and Pedro (courier); a test channel; Nequi, Bancolombia and cash.
-- 10000000-…-0002 Panadería La Espiga, the second business, for isolation:
--   Jorge does everything (owner, admin and cashier); a test channel; cash only.
-- A test channel's external id is its own id (ck_channels_simulator_external_id).

insert into public.tenants (id, name, status, timezone, greeting_text, delivery_fee) values
  ('10000000-0000-7000-8000-000000000001', 'Comedor Doña Rosa', 'ACTIVE', 'America/Bogota',
   'Gracias por comunicarse con Comedor Doña Rosa. Cuéntenos por favor en qué podemos servirle.', 3000),
  ('10000000-0000-7000-8000-000000000002', 'Panadería La Espiga', 'ACTIVE', 'America/Bogota',
   'Gracias por comunicarse con Panadería La Espiga. Cuéntenos por favor en qué podemos servirle.', 2000)
on conflict (id) do nothing;

insert into public.tenant_members (id, tenant_id, phone, display_name, status) values
  ('20000000-0000-7000-8000-000000000001', '10000000-0000-7000-8000-000000000001', '+573000000010', 'Rosa', 'ACTIVE'),
  ('20000000-0000-7000-8000-000000000002', '10000000-0000-7000-8000-000000000001', '+573000000011', 'Luisa', 'ACTIVE'),
  ('20000000-0000-7000-8000-000000000003', '10000000-0000-7000-8000-000000000001', '+573000000012', 'Pedro', 'ACTIVE'),
  ('20000000-0000-7000-8000-000000000004', '10000000-0000-7000-8000-000000000002', '+573000000020', 'Jorge', 'ACTIVE')
on conflict (id) do nothing;

insert into public.member_roles (tenant_id, member_id, role) values
  ('10000000-0000-7000-8000-000000000001', '20000000-0000-7000-8000-000000000001', 'OWNER'),
  ('10000000-0000-7000-8000-000000000001', '20000000-0000-7000-8000-000000000001', 'ADMIN'),
  ('10000000-0000-7000-8000-000000000001', '20000000-0000-7000-8000-000000000002', 'CASHIER'),
  ('10000000-0000-7000-8000-000000000001', '20000000-0000-7000-8000-000000000003', 'COURIER'),
  ('10000000-0000-7000-8000-000000000002', '20000000-0000-7000-8000-000000000004', 'OWNER'),
  ('10000000-0000-7000-8000-000000000002', '20000000-0000-7000-8000-000000000004', 'ADMIN'),
  ('10000000-0000-7000-8000-000000000002', '20000000-0000-7000-8000-000000000004', 'CASHIER')
on conflict (member_id, role) do nothing;

insert into public.channels (id, tenant_id, kind, external_id, display_phone, status) values
  ('30000000-0000-7000-8000-000000000001', '10000000-0000-7000-8000-000000000001', 'SIMULATOR',
   '30000000-0000-7000-8000-000000000001', '+573000000001', 'ACTIVE'),
  ('30000000-0000-7000-8000-000000000002', '10000000-0000-7000-8000-000000000002', 'SIMULATOR',
   '30000000-0000-7000-8000-000000000002', '+573000000002', 'ACTIVE')
on conflict (id) do nothing;

insert into public.payment_methods (id, tenant_id, kind, account_number, account_type, holder_name, is_enabled, sort_order) values
  ('40000000-0000-7000-8000-000000000001', '10000000-0000-7000-8000-000000000001', 'NEQUI', '300 000 0000', null, 'Comedor Doña Rosa', true, 1),
  ('40000000-0000-7000-8000-000000000002', '10000000-0000-7000-8000-000000000001', 'BANCOLOMBIA', '000-000000-00', 'SAVINGS', 'Comedor Doña Rosa', true, 2),
  ('40000000-0000-7000-8000-000000000003', '10000000-0000-7000-8000-000000000001', 'CASH', null, null, null, true, 3),
  ('40000000-0000-7000-8000-000000000004', '10000000-0000-7000-8000-000000000002', 'CASH', null, null, null, true, 1)
on conflict (id) do nothing;
