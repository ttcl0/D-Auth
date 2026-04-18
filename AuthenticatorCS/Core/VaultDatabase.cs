using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace Authenticator.Core;

internal sealed class VaultDatabase : IDisposable
{
    private SqliteConnection _conn = null!;

    internal void Open(string path, byte[] aesKey)
    {
        Batteries_V2.Init();

        var hex = Convert.ToHexString(aesKey);
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWriteCreate
        };
        _conn = new SqliteConnection(builder.ToString());
        _conn.Open();

        using var pragma = _conn.CreateCommand();
        pragma.CommandText = $"PRAGMA key = \"x'{hex}'\";";
        pragma.ExecuteNonQuery();

        using var journal = _conn.CreateCommand();
        journal.CommandText = "PRAGMA journal_mode=WAL;";
        journal.ExecuteNonQuery();

        Migrate();
    }

    private void Migrate()
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS accounts (
                id      INTEGER PRIMARY KEY AUTOINCREMENT,
                name    TEXT    NOT NULL COLLATE NOCASE,
                issuer  TEXT    NOT NULL DEFAULT '',
                secret  TEXT    NOT NULL,
                digits  INTEGER NOT NULL DEFAULT 6,
                period  INTEGER NOT NULL DEFAULT 30,
                created INTEGER NOT NULL DEFAULT (unixepoch())
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_accounts_name ON accounts(name);
            """;
        cmd.ExecuteNonQuery();
    }

    internal IReadOnlyList<AccountRecord> LoadAll()
    {
        var list = new List<AccountRecord>();
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "SELECT id, name, issuer, secret, digits, period FROM accounts ORDER BY name;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetInt32(4), r.GetInt32(5)));
        return list;
    }

    internal void Insert(AccountRecord rec)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "INSERT INTO accounts(name,issuer,secret,digits,period) VALUES($n,$i,$s,$d,$p);";
        cmd.Parameters.AddWithValue("$n", rec.Name);
        cmd.Parameters.AddWithValue("$i", rec.Issuer);
        cmd.Parameters.AddWithValue("$s", rec.Secret);
        cmd.Parameters.AddWithValue("$d", rec.Digits);
        cmd.Parameters.AddWithValue("$p", rec.Period);
        cmd.ExecuteNonQuery();
    }

    internal void Delete(long id)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "DELETE FROM accounts WHERE id=$id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    internal void Rename(long id, string newName)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "UPDATE accounts SET name=$n WHERE id=$id;";
        cmd.Parameters.AddWithValue("$n", newName);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void Dispose() => _conn?.Dispose();
}

internal sealed record AccountRecord(long Id, string Name, string Issuer, string Secret, int Digits, int Period);
