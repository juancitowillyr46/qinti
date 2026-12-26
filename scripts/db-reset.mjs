// Prepares the LOCAL Supabase database from scratch, without `supabase db reset` (the migrations are EF Core's):
//   1. drops and recreates the public schema (Supabase's auth and storage stay untouched)
//   2. applies the EF Core migrations as postgres; they also create app_agent, its grants and the RLS policies
//   3. sets the local password of app_agent
//   4. loads database/seed/seed_local.sql (fictitious data)
//   5. if it exists, loads local/whatsapp-channel.sql: the WhatsApp channel of the test with Meta (hito 9), which git
//      ignores because it carries Meta's real ids
// Only acts on the local container supabase_db_qinti (started with `corepack pnpm db:start`).
// Needs Node, Docker and the .NET SDK; neither psql nor the EF CLI installed on the system.
import { spawnSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const container = 'supabase_db_qinti';
const agentPassword = process.env.APP_AGENT_PASSWORD ?? 'app_agent_local_password';
const migrationsConnection = 'Host=127.0.0.1;Port=54322;Database=postgres;Username=postgres;Password=postgres';

if (!/^[A-Za-z0-9_]+$/.test(agentPassword)) {
  fail('APP_AGENT_PASSWORD may only contain letters, numbers and underscores.');
}

function fail(message) {
  console.error(`db:reset: ${message}`);
  process.exit(1);
}

function run(command, args, options = {}) {
  const result = spawnSync(command, args, { cwd: root, stdio: ['pipe', 'inherit', 'inherit'], encoding: 'utf8', ...options });
  if (result.error || result.status !== 0) {
    fail(`failed: ${command} ${args.join(' ')}`);
  }
}

function psql(sql) {
  run('docker', ['exec', '-i', container, 'psql', '-v', 'ON_ERROR_STOP=1', '-q', '-U', 'postgres', '-d', 'postgres', '-f', '-'], { input: sql });
}

const state = spawnSync('docker', ['inspect', '-f', '{{.State.Running}}', container], { encoding: 'utf8' });
if (state.status !== 0 || state.stdout.trim() !== 'true') {
  fail(`the container ${container} is not running. Open Docker Desktop and run: corepack pnpm db:start`);
}

console.log('1/5 Recreating the public schema...');
psql(`
drop schema if exists public cascade;
create schema public;
grant usage on schema public to postgres, anon, authenticated, service_role;
-- No default privileges for anon or authenticated: Supabase's Data API must not reach the tables (docs/security.md 4).
alter default privileges in schema public grant all on tables to postgres, service_role;
alter default privileges in schema public grant all on functions to postgres, service_role;
alter default privileges in schema public grant all on sequences to postgres, service_role;
`);

console.log('2/5 Applying the EF Core migrations...');
run('dotnet', ['tool', 'restore']);
run('dotnet', ['ef', 'database', 'update', '--project', 'apps/api/src/Qinti.Api'], {
  env: { ...process.env, ConnectionStrings__Default: migrationsConnection },
});

console.log('3/5 Setting the local password of app_agent...');
psql(`alter role app_agent password '${agentPassword}';`);

console.log('4/5 Loading the seed...');
psql(readFileSync(join(root, 'database', 'seed', 'seed_local.sql'), 'utf8'));

const whatsAppChannel = join(root, 'local', 'whatsapp-channel.sql');
if (existsSync(whatsAppChannel)) {
  console.log('5/5 Loading local/whatsapp-channel.sql...');
  psql(readFileSync(whatsAppChannel, 'utf8'));
} else {
  console.log('5/5 No local/whatsapp-channel.sql: the business has only its test channel.');
}

const apiConnection = `Host=127.0.0.1;Port=54322;Database=postgres;Username=app_agent;Password=${agentPassword}`;
console.log('Done. The API connects as app_agent. Save its connection string once in User Secrets:');
console.log(`  dotnet user-secrets set ConnectionStrings:Default "${apiConnection}" --project apps/api/src/Qinti.Api`);
