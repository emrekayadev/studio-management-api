using Npgsql;
using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Çalışan hesaplarını ve açık girişleri studio.staff ile studio.staff_tokens tablolarında tutar.
public class PostgresStaffRepository(NpgsqlDataSource dataSource) : IStaffRepository
{
    private const string Columns = "s.id, s.name, s.username, s.password_hash, s.role, s.is_active, s.failed_count, s.locked_until";

    public IReadOnlyList<Staff> GetStaff() => Query($"SELECT {Columns} FROM studio.staff s ORDER BY s.id");
    public Staff? GetStaffById(int id) => Query($"SELECT {Columns} FROM studio.staff s WHERE s.id = @id", ("id", id)).SingleOrDefault();
    public Staff? FindByUsername(string username)
        => Query($"SELECT {Columns} FROM studio.staff s WHERE s.username = @username", ("username", username)).SingleOrDefault();

    public Staff? AddStaff(Staff staff, bool onlyIfEmpty = false)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        // İlk kurulumda iki istek aynı anda gelirse yalnızca biri yönetici olur.
        if (onlyIfEmpty)
            using (var gate = new NpgsqlCommand("SELECT pg_advisory_xact_lock(727001)", connection, transaction)) gate.ExecuteNonQuery();
        using var command = new NpgsqlCommand($"""
            INSERT INTO studio.staff AS s (name, username, password_hash, role, is_active)
            SELECT @name, @username, @hash, @role, @active
            WHERE NOT @onlyIfEmpty OR NOT EXISTS (SELECT 1 FROM studio.staff)
            RETURNING {Columns}
            """, connection, transaction);
        foreach (var (name, value) in new (string, object)[] { ("name", staff.Name), ("username", staff.Username),
            ("hash", staff.PasswordHash), ("role", staff.Role), ("active", staff.IsActive), ("onlyIfEmpty", onlyIfEmpty) })
            command.Parameters.AddWithValue(name, value);
        Staff? saved = null;
        using (var reader = command.ExecuteReader()) if (reader.Read()) saved = Read(reader);
        transaction.Commit();
        return saved;
    }

    public void UpdateStaff(Staff staff) => Execute("""
        UPDATE studio.staff SET name = @name, username = @username, role = @role, is_active = @active WHERE id = @id
        """, ("name", staff.Name), ("username", staff.Username), ("role", staff.Role), ("active", staff.IsActive), ("id", staff.Id));
    public void UpdatePassword(int id, string passwordHash) => Execute("""
        UPDATE studio.staff SET password_hash = @hash, failed_count = 0, locked_until = NULL WHERE id = @id
        """, ("hash", passwordHash), ("id", id));
    public void DeleteStaff(int id) => Execute("DELETE FROM studio.staff WHERE id = @id", ("id", id));
    // Sayaç tek UPDATE içinde artar; aynı anda gelen denemeler sınırı aşamaz.
    public void RecordFailure(int id, int limit, DateTime lockUntil) => Execute("""
        UPDATE studio.staff SET failed_count = CASE WHEN failed_count + 1 >= @limit THEN 0 ELSE failed_count + 1 END,
            locked_until = CASE WHEN failed_count + 1 >= @limit THEN @until ELSE locked_until END WHERE id = @id
        """, ("limit", limit), ("until", lockUntil), ("id", id));
    public void ClearFailures(int id) => Execute("UPDATE studio.staff SET failed_count = 0, locked_until = NULL WHERE id = @id", ("id", id));

    public void AddToken(string tokenHash, int staffId, DateTime expiresAt) => Execute("""
        WITH expired AS (DELETE FROM studio.staff_tokens WHERE expires_at < now())
        INSERT INTO studio.staff_tokens (token_hash, staff_id, expires_at) VALUES (@hash, @id, @expires)
        """, ("hash", tokenHash), ("id", staffId), ("expires", expiresAt));
    public Staff? FindByToken(string tokenHash, DateTime now) => Query($"""
        SELECT {Columns} FROM studio.staff_tokens t JOIN studio.staff s ON s.id = t.staff_id
        WHERE t.token_hash = @hash AND t.expires_at > @now AND s.is_active
        """, ("hash", tokenHash), ("now", now)).SingleOrDefault();
    public void DeleteToken(string tokenHash) => Execute("DELETE FROM studio.staff_tokens WHERE token_hash = @hash", ("hash", tokenHash));
    public void DeleteTokensOf(int staffId) => Execute("DELETE FROM studio.staff_tokens WHERE staff_id = @id", ("id", staffId));

    private List<Staff> Query(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = Create(sql, parameters);
        using var reader = command.ExecuteReader();
        var rows = new List<Staff>();
        while (reader.Read()) rows.Add(Read(reader));
        return rows;
    }
    private void Execute(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = Create(sql, parameters);
        command.ExecuteNonQuery();
    }
    private NpgsqlCommand Create(string sql, (string Name, object Value)[] parameters)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        return command;
    }
    private static Staff Read(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetString(2), row.GetString(3),
        row.GetString(4), row.GetBoolean(5), row.GetInt32(6), row.IsDBNull(7) ? null : row.GetDateTime(7));
}
