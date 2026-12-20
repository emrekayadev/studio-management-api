using Npgsql;
using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Kayıtları kalıcı saklamak için aynı veri işlemlerini PostgreSQL’de yürütür.
// Aynı sözleşme ve modeller: Controller / Service / DTO katmanları değişmez.
public class PostgresStudioRepository(NpgsqlDataSource dataSource) : IStudioRepository
{
    public void CheckConnection()
    {
        using var command = dataSource.CreateCommand("""
            SELECT id, name FROM studio.rooms LIMIT 0;
            SELECT id, name, hourly_fee FROM studio.trainers LIMIT 0;
            SELECT id, name, prerequisite_id FROM studio.lesson_types LIMIT 0;
            SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id, capacity FROM studio.sessions LIMIT 0;
            SELECT id, session_id, member_id FROM studio.session_registrations LIMIT 0;
            SELECT id, username, password_hash, role, is_active, failed_count, locked_until FROM studio.staff LIMIT 0;
            SELECT token_hash, staff_id, expires_at FROM studio.staff_tokens LIMIT 0;
            SELECT id, name, monthly_fee FROM studio.members LIMIT 0;
            SELECT member_id, lesson_type_id FROM studio.enrollments LIMIT 0;
            SELECT member_id, period, amount, is_paid, paid_on FROM studio.membership_dues LIMIT 0;
            """);
        command.ExecuteNonQuery();
    }

    // Sınıf, eğitmen ve ders türü
    public IReadOnlyList<Room> GetRooms() => Query("SELECT id, name FROM studio.rooms ORDER BY id",
        ReadRoom);
    public Room? GetRoom(int id) => Query("SELECT id, name FROM studio.rooms WHERE id = @id", ReadRoom, ("id", id)).SingleOrDefault();
    public Room AddRoom(string name) => Query("INSERT INTO studio.rooms (name) VALUES (@name) RETURNING id, name",
        ReadRoom, ("name", name)).Single();
    public void UpdateRoom(Room room) => Update("UPDATE studio.rooms SET name = @name WHERE id = @id",
        ("name", room.Name), ("id", room.Id));
    public void DeleteRoom(int id) => Update("DELETE FROM studio.rooms WHERE id = @id", ("id", id));

    public IReadOnlyList<Trainer> GetTrainers() => Query("SELECT id, name, hourly_fee FROM studio.trainers ORDER BY id", ReadTrainer);
    public Trainer? GetTrainer(int id) => Query("SELECT id, name, hourly_fee FROM studio.trainers WHERE id = @id",
        ReadTrainer, ("id", id)).SingleOrDefault();
    public void UpdateTrainer(Trainer trainer) => Update("UPDATE studio.trainers SET name = @name, hourly_fee = @fee WHERE id = @id",
        ("name", trainer.Name), ("fee", trainer.HourlyFee), ("id", trainer.Id));
    public Trainer AddTrainer(string name, decimal hourlyFee) => Query("""
        INSERT INTO studio.trainers (name, hourly_fee) VALUES (@name, @fee) RETURNING id, name, hourly_fee
        """, ReadTrainer, ("name", name), ("fee", hourlyFee)).Single();
    public void DeleteTrainer(int id) => Update("DELETE FROM studio.trainers WHERE id = @id", ("id", id));

    public IReadOnlyList<LessonType> GetLessonTypes() => Query("SELECT id, name, prerequisite_id FROM studio.lesson_types ORDER BY id",
        ReadLessonType);
    public LessonType? GetLessonType(int id) => Query("SELECT id, name, prerequisite_id FROM studio.lesson_types WHERE id = @id",
        ReadLessonType, ("id", id)).SingleOrDefault();
    public LessonType AddLessonType(string name, int? prerequisiteId) => Query("""
        INSERT INTO studio.lesson_types (name, prerequisite_id) VALUES (@name, @prerequisite) RETURNING id, name, prerequisite_id
        """, ReadLessonType, ("name", name), ("prerequisite", prerequisiteId is { } id ? id : DBNull.Value)).Single();
    public void UpdateLessonType(LessonType lessonType) => Update("""
        UPDATE studio.lesson_types SET name = @name, prerequisite_id = @prerequisite WHERE id = @id
        """, ("name", lessonType.Name), ("prerequisite", lessonType.PrerequisiteId is { } id ? id : DBNull.Value), ("id", lessonType.Id));
    public void DeleteLessonType(int id) => Update("DELETE FROM studio.lesson_types WHERE id = @id", ("id", id));

    // Silmeden önce sorulan bağlı kayıt sayıları: satırlar taşınmaz, saymayı veritabanı yapar.
    public int CountSessionsByRoom(int roomId) => Count("SELECT count(*) FROM studio.sessions WHERE room_id = @id", roomId);
    public int CountSessionsByTrainer(int trainerId) => Count("SELECT count(*) FROM studio.sessions WHERE trainer_id = @id", trainerId);
    public int CountSessionsByLessonType(int lessonTypeId) => Count("SELECT count(*) FROM studio.sessions WHERE lesson_type_id = @id", lessonTypeId);
    public int CountEnrollmentsByLessonType(int lessonTypeId) => Count("SELECT count(*) FROM studio.enrollments WHERE lesson_type_id = @id", lessonTypeId);

    // Ders programı
    private const string SessionColumns = "s.id, s.session_date, s.start_time, s.lesson_type_id, s.room_id, s.trainer_id, s.capacity";

    public IReadOnlyList<Session> GetSessions(DateOnly? startDate = null, DateOnly? endDate = null, int? roomId = null)
    {
        var sql = $"SELECT {SessionColumns} FROM studio.sessions s WHERE true";
        var parameters = new List<(string, object)>();
        if (startDate.HasValue) { sql += " AND s.session_date >= @start"; parameters.Add(("start", startDate.Value)); }
        if (endDate.HasValue) { sql += " AND s.session_date <= @end"; parameters.Add(("end", endDate.Value)); }
        if (roomId.HasValue) { sql += " AND s.room_id = @room"; parameters.Add(("room", roomId.Value)); }
        return Query(sql + " ORDER BY s.session_date, s.start_time, s.id", ReadSession, parameters.ToArray());
    }
    public Session? GetSession(int id) => Query($"SELECT {SessionColumns} FROM studio.sessions s WHERE s.id = @id",
        ReadSession, ("id", id)).SingleOrDefault();
    public Session AddSession(Session session) => Query($"""
        INSERT INTO studio.sessions AS s (session_date, start_time, lesson_type_id, room_id, trainer_id, capacity)
        VALUES (@date, @time, @lesson, @room, @trainer, @capacity)
        RETURNING {SessionColumns}
        """, ReadSession, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId),
        ("room", session.RoomId), ("trainer", session.TrainerId), ("capacity", session.Capacity)).Single();
    public void UpdateSession(Session session) => Update("""
        UPDATE studio.sessions SET session_date = @date, start_time = @time, lesson_type_id = @lesson,
        room_id = @room, trainer_id = @trainer, capacity = @capacity WHERE id = @id
        """, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId), ("room", session.RoomId),
        ("trainer", session.TrainerId), ("capacity", session.Capacity), ("id", session.Id));
    // session_registrations satırlarını ON DELETE CASCADE kaldırır; üyelere dokunulmaz.
    public void DeleteSession(int id) => Update("DELETE FROM studio.sessions WHERE id = @id", ("id", id));

    // Oturum katılımcıları
    public IReadOnlyList<SessionRegistration> GetRegistrations(int sessionId) => Query("""
        SELECT id, session_id, member_id FROM studio.session_registrations WHERE session_id = @id ORDER BY id
        """, row => new SessionRegistration(row.GetInt32(0), row.GetInt32(1), row.GetInt32(2)), ("id", sessionId));
    public IReadOnlyDictionary<int, int> CountRegistrations(IReadOnlyList<int> sessionIds) => Query("""
        SELECT session_id, count(*) FROM studio.session_registrations WHERE session_id = ANY(@ids) GROUP BY session_id
        """, row => (Id: row.GetInt32(0), Count: (int)row.GetInt64(1)), ("ids", sessionIds.ToArray()))
        .ToDictionary(x => x.Id, x => x.Count);
    public IReadOnlyList<(Session Session, int Position)> GetMemberSessions(int memberId) => Query($"""
        SELECT {SessionColumns}, (SELECT count(*) FROM studio.session_registrations o
                                  WHERE o.session_id = r.session_id AND o.id <= r.id)
        FROM studio.session_registrations r JOIN studio.sessions s ON s.id = r.session_id
        WHERE r.member_id = @id ORDER BY s.session_date DESC, s.start_time, s.id
        """, row => (ReadSession(row), (int)row.GetInt64(7)), ("id", memberId));
    public bool HasEarlierRegistration(int memberId, int lessonTypeId, Session before) => Query("""
        SELECT EXISTS (
            SELECT 1 FROM studio.session_registrations r JOIN studio.sessions s ON s.id = r.session_id
            WHERE r.member_id = @member AND s.lesson_type_id = @lesson
              AND (s.session_date, s.start_time) < (@date, @time)
              AND (SELECT count(*) FROM studio.session_registrations o WHERE o.session_id = r.session_id AND o.id <= r.id) <= s.capacity)
        """, row => row.GetBoolean(0), ("member", memberId), ("lesson", lessonTypeId),
        ("date", before.Date), ("time", before.Time)).Single();
    public void AddRegistration(int sessionId, int memberId) => Update("""
        INSERT INTO studio.session_registrations (session_id, member_id) VALUES (@session, @member)
        """, ("session", sessionId), ("member", memberId));
    public bool DeleteRegistration(int sessionId, int memberId)
    {
        using var command = CreateCommand("DELETE FROM studio.session_registrations WHERE session_id = @session AND member_id = @member",
            [("session", sessionId), ("member", memberId)]);
        return command.ExecuteNonQuery() > 0;
    }

    // Üye ve aylık aidat tutarı
    public IReadOnlyList<Member> GetMembers() => Query("SELECT id, name, monthly_fee FROM studio.members ORDER BY id", ReadMember);
    public Member? GetMember(int id) => Query("SELECT id, name, monthly_fee FROM studio.members WHERE id = @id",
        ReadMember, ("id", id)).SingleOrDefault();
    public Member AddMember(string name) => Query("""
        INSERT INTO studio.members (name, monthly_fee) VALUES (@name, 0)
        RETURNING id, name, monthly_fee
        """, ReadMember, ("name", name)).Single();
    public void UpdateMemberName(int id, string name) => Update("UPDATE studio.members SET name = @name WHERE id = @id",
        ("name", name), ("id", id));
    public void DeleteMember(int id)
    {
        // Bağlı kayıtlar ve üye birlikte silinir; biri başarısız olursa hiçbiri silinmez.
        // Ödenmiş aidat kalırsa yabancı anahtar silmeyi reddeder ve transaction geri alınır.
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        foreach (var sql in new[]
        {
            "DELETE FROM studio.session_registrations WHERE member_id = @id",
            "DELETE FROM studio.enrollments WHERE member_id = @id",
            "DELETE FROM studio.membership_dues WHERE member_id = @id AND NOT is_paid",
            "DELETE FROM studio.members WHERE id = @id"
        })
        {
            using var command = new NpgsqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("id", id);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }
    public int CountPaidDues(int memberId) => Count("SELECT count(*) FROM studio.membership_dues WHERE member_id = @id AND is_paid", memberId);
    public void UpdateMonthlyFee(int id, decimal amount) => Update("UPDATE studio.members SET monthly_fee = @amount WHERE id = @id",
        ("amount", amount), ("id", id));

    // Üye ders kayıtları
    public IReadOnlyList<Enrollment> GetEnrollments(int memberId) => Query("""
        SELECT member_id, lesson_type_id FROM studio.enrollments WHERE member_id = @id ORDER BY lesson_type_id
        """, row => new Enrollment(row.GetInt32(0), row.GetInt32(1)), ("id", memberId));

    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        // Aynı üyenin iki eşzamanlı değişikliği birbirinin derslerini karıştırmaz.
        using var memberLock = new NpgsqlCommand("SELECT id FROM studio.members WHERE id = @id FOR UPDATE", connection, transaction);
        memberLock.Parameters.AddWithValue("id", memberId);
        if (memberLock.ExecuteScalar() is null) throw new KeyNotFoundException("Üye bulunamadı.");
        using var delete = new NpgsqlCommand("DELETE FROM studio.enrollments WHERE member_id = @id", connection, transaction);
        delete.Parameters.AddWithValue("id", memberId);
        delete.ExecuteNonQuery();
        foreach (var lessonId in lessonTypeIds)
        {
            using var insert = new NpgsqlCommand("INSERT INTO studio.enrollments (member_id, lesson_type_id) VALUES (@member, @lesson)", connection, transaction);
            insert.Parameters.AddWithValue("member", memberId);
            insert.Parameters.AddWithValue("lesson", lessonId);
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    // Aylık ödeme kayıtları
    public MembershipDue? GetDue(int memberId, string period) => Query("""
        SELECT member_id, period, amount, is_paid, paid_on FROM studio.membership_dues
        WHERE member_id = @id AND period = @period
        """, ReadDue, ("id", memberId), ("period", period)).SingleOrDefault();
    public void SaveDue(MembershipDue due) => Update("""
        INSERT INTO studio.membership_dues (member_id, period, amount, is_paid, paid_on) VALUES (@id, @period, @amount, @paid, @paidOn)
        ON CONFLICT (member_id, period) DO UPDATE
        SET amount = EXCLUDED.amount, is_paid = EXCLUDED.is_paid, paid_on = EXCLUDED.paid_on
        """, ("id", due.MemberId), ("period", due.Period), ("amount", due.Amount), ("paid", due.IsPaid),
        ("paidOn", due.PaidOn is { } day ? day : DBNull.Value));
    public IReadOnlyList<MembershipDue> GetDues(string? period, bool? isPaid)
    {
        var sql = "SELECT member_id, period, amount, is_paid, paid_on FROM studio.membership_dues WHERE true";
        var parameters = new List<(string, object)>();
        if (period is not null) { sql += " AND period = @period"; parameters.Add(("period", period)); }
        if (isPaid.HasValue) { sql += " AND is_paid = @paid"; parameters.Add(("paid", isPaid.Value)); }
        return Query(sql + " ORDER BY period DESC, member_id", ReadDue, parameters.ToArray());
    }
    public void DeleteDue(int memberId, string period) => Update(
        "DELETE FROM studio.membership_dues WHERE member_id = @id AND period = @period", ("id", memberId), ("period", period));

    // Raporlar: tek geçişte iki ayrı toplam. FILTER sayesinde ödenen ile bekleyen birbirine karışmaz.
    public RevenueTotals GetRevenueTotals(DateOnly start, DateOnly end, string lastPeriod) => Query("""
        SELECT COALESCE(sum(amount) FILTER (WHERE is_paid), 0), count(*) FILTER (WHERE is_paid),
               COALESCE(sum(amount) FILTER (WHERE NOT is_paid), 0), count(*) FILTER (WHERE NOT is_paid)
        FROM studio.membership_dues
        WHERE (is_paid AND paid_on BETWEEN @start AND @end) OR (NOT is_paid AND period <= @last)
        """, row => new RevenueTotals(row.GetDecimal(0), (int)row.GetInt64(1), row.GetDecimal(2), (int)row.GetInt64(3)),
        ("start", start), ("end", end), ("last", lastPeriod)).Single();
    public IReadOnlyList<DailyCollection> GetDailyCollections(DateOnly start, DateOnly end) => Query("""
        SELECT paid_on, sum(amount) FROM studio.membership_dues
        WHERE is_paid AND paid_on BETWEEN @start AND @end GROUP BY paid_on ORDER BY paid_on
        """, row => new DailyCollection(row.GetFieldValue<DateOnly>(0), row.GetDecimal(1)), ("start", start), ("end", end));
    public IReadOnlyList<TrainerWorkload> GetTrainerWorkloads(DateOnly start, DateOnly end) => Query("""
        SELECT t.id, t.name, count(s.id), t.hourly_fee FROM studio.trainers t
        LEFT JOIN studio.sessions s ON s.trainer_id = t.id AND s.session_date BETWEEN @start AND @end
        GROUP BY t.id, t.name, t.hourly_fee ORDER BY t.id
        """, row => new TrainerWorkload(row.GetInt32(0), row.GetString(1), (int)row.GetInt64(2), row.GetDecimal(3)),
        ("start", start), ("end", end));

    private List<T> Query<T>(string sql, Func<NpgsqlDataReader, T> map, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        using var reader = command.ExecuteReader();
        var results = new List<T>();
        while (reader.Read()) results.Add(map(reader));
        return results;
    }
    private void Update(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        if (command.ExecuteNonQuery() == 0) throw new KeyNotFoundException("Kayıt bulunamadı.");
    }
    private NpgsqlCommand CreateCommand(string sql, (string Name, object Value)[] parameters)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        return command;
    }
    private int Count(string sql, int id) => Query(sql, row => (int)row.GetInt64(0), ("id", id)).Single();
    private static MembershipDue ReadDue(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2),
        row.GetBoolean(3), row.IsDBNull(4) ? null : row.GetFieldValue<DateOnly>(4));
    private static Room ReadRoom(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1));
    private static LessonType ReadLessonType(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1),
        row.IsDBNull(2) ? null : row.GetInt32(2));
    private static Trainer ReadTrainer(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    private static Member ReadMember(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    private static Session ReadSession(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetFieldValue<DateOnly>(1),
        row.GetFieldValue<TimeOnly>(2), row.GetInt32(3), row.GetInt32(4), row.GetInt32(5), row.GetInt32(6));
}
