-- Development seed. FICTITIOUS data only: the businesses, names, phone numbers and accounts are made up. Idempotent.
-- Loaded with the migrations user, which RLS does not limit; never with app_agent.
--
-- 10000000-…-0001 Comedor Doña Rosa (the demo's business):
--   Rosa (owner and admin), Luisa (cashier) and Pedro (courier); a test channel; Nequi, Bancolombia and cash;
--   the demo's lunch at $14.000 with three secos to choose from, and a churrasco.
-- 10000000-…-0002 Panadería La Espiga, the second business, for isolation:
--   Jorge does everything (owner, admin and cashier); a test channel; cash only; pan de bono and café con leche.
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

insert into public.dishes (id, tenant_id, name, category, aliases, is_active) values
  ('50000000-0000-7000-8000-000000000001', '10000000-0000-7000-8000-000000000001', 'Pollo guisado', 'MAIN', array['guiso de pollo', 'pollo'], true),
  ('50000000-0000-7000-8000-000000000002', '10000000-0000-7000-8000-000000000001', 'Carne asada', 'MAIN', array['carne'], true),
  ('50000000-0000-7000-8000-000000000003', '10000000-0000-7000-8000-000000000001', 'Pescado frito', 'MAIN', array['pescado'], true),
  ('50000000-0000-7000-8000-000000000004', '10000000-0000-7000-8000-000000000001', 'Churrasco', 'MAIN', array[]::text[], true),
  ('50000000-0000-7000-8000-000000000011', '10000000-0000-7000-8000-000000000002', 'Pan de bono', 'SIDE', array[]::text[], true),
  ('50000000-0000-7000-8000-000000000012', '10000000-0000-7000-8000-000000000002', 'Café con leche', 'DRINK', array['café'], true)
on conflict (id) do nothing;

-- The menu of today and of the next 13 days, so the agent has something to sell whenever the seed is loaded. A real
-- business publishes each day's menu with its closing time (scenario 5, decision 15a); here every day is already
-- PUBLISHED and takes orders until 23:59, to try the agent at any hour. Ids carry the date (YYYYMMDD).
with days as (select (now() at time zone 'America/Bogota')::date + n as day from generate_series(0, 13) as g(n))
insert into public.daily_menus (id, tenant_id, service_date, status, orders_until)
select ('60000000-0000-7000-8000-' || to_char(day, 'YYYYMMDD') || b.suffix)::uuid, b.tenant_id, day, 'PUBLISHED',
       (day + time '23:59') at time zone 'America/Bogota'
from days cross join (values
  ('10000000-0000-7000-8000-000000000001'::uuid, '0001'),
  ('10000000-0000-7000-8000-000000000002'::uuid, '0002')
) as b(tenant_id, suffix)
on conflict do nothing;

with days as (select (now() at time zone 'America/Bogota')::date + n as day from generate_series(0, 13) as g(n))
insert into public.menu_offers (id, tenant_id, daily_menu_id, name, description, price, choice_label, sort_order)
select ('61000000-0000-7000-8000-' || to_char(day, 'YYYYMMDD') || o.suffix)::uuid, o.tenant_id,
       ('60000000-0000-7000-8000-' || to_char(day, 'YYYYMMDD') || o.menu_suffix)::uuid,
       o.name, o.description, o.price, o.choice_label, o.sort_order
from days cross join (values
  ('0001', '10000000-0000-7000-8000-000000000001'::uuid, '0001', 'Almuerzo del día', 'Sopa de ajiaco, arroz, ensalada y jugo', 14000, 'Seco', 1),
  ('0002', '10000000-0000-7000-8000-000000000001'::uuid, '0001', 'Churrasco', 'Con papa criolla y ensalada', 28000, null, 2),
  ('0011', '10000000-0000-7000-8000-000000000002'::uuid, '0002', 'Pan de bono', null, 2500, null, 1),
  ('0012', '10000000-0000-7000-8000-000000000002'::uuid, '0002', 'Café con leche', null, 3000, null, 2)
) as o(suffix, tenant_id, menu_suffix, name, description, price, choice_label, sort_order)
on conflict do nothing;

with days as (select (now() at time zone 'America/Bogota')::date + n as day from generate_series(0, 13) as g(n))
insert into public.menu_offer_options (id, tenant_id, offer_id, dish_id, extra_price, sold_count)
select ('62000000-0000-7000-8000-' || to_char(day, 'YYYYMMDD') || x.suffix)::uuid, x.tenant_id,
       ('61000000-0000-7000-8000-' || to_char(day, 'YYYYMMDD') || x.offer_suffix)::uuid, x.dish_id, 0, 0
from days cross join (values
  ('0001', '10000000-0000-7000-8000-000000000001'::uuid, '0001', '50000000-0000-7000-8000-000000000001'::uuid),
  ('0002', '10000000-0000-7000-8000-000000000001'::uuid, '0001', '50000000-0000-7000-8000-000000000002'::uuid),
  ('0003', '10000000-0000-7000-8000-000000000001'::uuid, '0001', '50000000-0000-7000-8000-000000000003'::uuid),
  ('0004', '10000000-0000-7000-8000-000000000001'::uuid, '0002', '50000000-0000-7000-8000-000000000004'::uuid),
  ('0011', '10000000-0000-7000-8000-000000000002'::uuid, '0011', '50000000-0000-7000-8000-000000000011'::uuid),
  ('0012', '10000000-0000-7000-8000-000000000002'::uuid, '0012', '50000000-0000-7000-8000-000000000012'::uuid)
) as x(suffix, tenant_id, offer_suffix, dish_id)
on conflict do nothing;
