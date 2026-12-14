using DotNetEnv;
using Npgsql;

namespace Mastermind.Data;

public static class NeonConnection
{
    // Loads .env.local (or .env) and returns the connection string in Npgsql's format
    public static string Get(string name = "DATABASE_URL")
    {
        Env.NoClobber().LoadMulti(new[] { ".env.local", ".env" });
        var databaseUrl = Environment.GetEnvironmentVariable(name)
            ?? throw new InvalidOperationException($"{name} is not set.");
        return ToNpgsqlConnectionString(databaseUrl);
    }

    // Npgsql takes keyword connection strings, not postgresql:// URLs
    static string ToNpgsqlConnectionString(string url)
    {
        var uri = new Uri(url);
        var userInfo = uri.UserInfo.Split(':', 2);
        return new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = Uri.UnescapeDataString(userInfo[1]),
            SslMode = SslMode.VerifyFull,
            ChannelBinding = ChannelBinding.Require,
        }.ConnectionString;
    }
}
