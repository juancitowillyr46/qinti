namespace Qinti.Integration.Tests;

internal static class TestImages
{
    // The same Postgres as the local Supabase of the pinned CLI (package.json); never a floating tag.
    // From ghcr.io, with the same digest as on public.ecr.aws: ECR Public allows 500 GB a month of anonymous
    // pulls per IP, and GitHub's hosted runners share their IPs ("Data limit exceeded" in CI).
    public const string SupabasePostgres = "ghcr.io/supabase/postgres:17.12.0.006";
}
