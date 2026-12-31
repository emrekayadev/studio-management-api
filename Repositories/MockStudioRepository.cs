using System.Globalization;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Repositories;

// Veritabanı olmadan çalışabilmek için örnek kayıtları uygulama belleğinde tutar.
public class MockStudioRepository : IStudioRepository
{
    private readonly object gate = new();
    private readonly List<Room> rooms = [new(1, "Papatya Sınıfı"), new(2, "Lale Sınıfı"), new(3, "Çınar Sınıfı")];
    private readonly List<Trainer> trainers = [new(1, "Ece", 250), new(2, "Deniz", 300), new(3, "Mert", 250), new(4, "İpek", 300)];
    private readonly List<LessonType> lessonTypes = [new(1, "Temel Telefon"), new(2, "WhatsApp", 1),
        new(3, "Görüntülü Arama", 1), new(4, "e-Devlet", 1), new(5, "İnternette Güvenlik"), new(6, "Fotoğraf Çekme", 1)];
    private readonly List<Member> members = new[] { "Hatice Yılmaz", "Mehmet Demir", "Ayşe Kara", "Hüseyin Aydın",
        "Emine Şahin", "Mustafa Çelik", "Fatma Arslan", "İbrahim Koç", "Zeliha Doğan", "Osman Kurt",
        "Şükran Polat", "Halil Öztürk", "Nermin Aksoy", "Yusuf Güneş" }
        .Select((name, index) => new Member(index + 1, name, 400)).ToList();
    private readonly List<Enrollment> enrollments = Enumerable.Range(1, 14)
        .Select(id => new Enrollment(id, (id - 1) % 6 + 1)).ToList();
    private readonly List<Session> sessions;
    private readonly List<SessionRegistration> registrations =
        [new(1, 1, 1), new(2, 1, 2), new(3, 1, 3), new(4, 1, 4), new(5, 1, 5),
            new(6, 2, 1), new(7, 2, 2), new(8, 3, 3), new(9, 3, 4), new(10, 3, 5)];
    private readonly List<MembershipDue> dues;
    private int nextRoomId = 4;
    private int nextTrainerId = 5;
    private int nextLessonTypeId = 7;
    private int nextRegistrationId = 11;
    private int nextSessionId = 7;
    private int nextMemberId = 15;
    private readonly StudioClock clock;
    private readonly bool dailyDemoDates;
    private readonly DateOnly seedDate;

    public MockStudioRepository(StudioClock clock, bool dailyDemoDates = false)
    {
        this.clock = clock;
        this.dailyDemoDates = dailyDemoDates;
        var today = clock.Today;
        seedDate = today;
        sessions = [
            new(1, today.AddDays(-1), new TimeOnly(10, 0), 1, 1, 1),
            new(2, today, new TimeOnly(10, 0), 2, 1, 1),
            new(3, today, new TimeOnly(11, 30), 4, 2, 2, Capacity: 2),
            new(4, today, new TimeOnly(14, 0), 5, 3, 4),
            new(5, today.AddDays(1), new TimeOnly(10, 0), 1, 1, 3),
            new(6, today.AddDays(1), new TimeOnly(14, 0), 3, 2, 2)
        ];
        var period = today.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        dues = [new(1, period, 400, true, today), new(2, period, 400, false), new(3, period, 400, true, today)];
    }

    // Kopya listeler ve değiştirilemez record'lar, verinin dışarıdan değiştirilmesini önler.

    // Sınıf, eğitmen ve ders türü
    public IReadOnlyList<Room> GetRooms() { lock (gate) return rooms.ToArray(); }
    public Room? GetRoom(int id) { lock (gate) return rooms.Find(x => x.Id == id); }
    public Room AddRoom(string name)
    {
        lock (gate)
        {
            var room = new Room(nextRoomId++, name);
            rooms.Add(room);
            return room;
        }
    }
    public void UpdateRoom(Room room)
    {
        lock (gate) rooms[rooms.FindIndex(x => x.Id == room.Id)] = room;
    }
    public void DeleteRoom(int id) { lock (gate) rooms.RemoveAll(x => x.Id == id); }

    public IReadOnlyList<LessonType> GetLessonTypes() { lock (gate) return lessonTypes.ToArray(); }
    public LessonType? GetLessonType(int id) { lock (gate) return lessonTypes.Find(x => x.Id == id); }
    public LessonType AddLessonType(string name, int? prerequisiteId)
    {
        lock (gate)
        {
            var lessonType = new LessonType(nextLessonTypeId++, name, prerequisiteId);
            lessonTypes.Add(lessonType);
            return lessonType;
        }
    }
    public void UpdateLessonType(LessonType lessonType)
    {
        lock (gate) lessonTypes[lessonTypes.FindIndex(x => x.Id == lessonType.Id)] = lessonType;
    }
    public void DeleteLessonType(int id) { lock (gate) lessonTypes.RemoveAll(x => x.Id == id); }

    public IReadOnlyList<Trainer> GetTrainers() { lock (gate) return trainers.ToArray(); }
    public Trainer? GetTrainer(int id) { lock (gate) return trainers.Find(x => x.Id == id); }
    public void UpdateTrainer(Trainer trainer)
    {
        lock (gate) trainers[trainers.FindIndex(x => x.Id == trainer.Id)] = trainer;
    }
    public Trainer AddTrainer(string name, decimal hourlyFee)
    {
        lock (gate)
        {
            var trainer = new Trainer(nextTrainerId++, name, hourlyFee);
            trainers.Add(trainer);
            return trainer;
        }
    }
    public void DeleteTrainer(int id) { lock (gate) trainers.RemoveAll(x => x.Id == id); }

    // Silmeden önce sorulan bağlı kayıt sayıları
    public int CountSessionsByRoom(int roomId) { lock (gate) return sessions.Count(x => x.RoomId == roomId); }
    public int CountSessionsByTrainer(int trainerId) { lock (gate) return sessions.Count(x => x.TrainerId == trainerId); }
    public int CountSessionsByLessonType(int lessonTypeId) { lock (gate) return sessions.Count(x => x.LessonTypeId == lessonTypeId); }
    public int CountEnrollmentsByLessonType(int lessonTypeId) { lock (gate) return enrollments.Count(x => x.LessonTypeId == lessonTypeId); }

    // Ders programı
    public IReadOnlyList<Session> GetSessions(DateOnly? startDate = null, DateOnly? endDate = null, int? roomId = null)
    {
        lock (gate) return sessions.Select(x => dailyDemoDates
            ? x with { Date = clock.Today.AddDays(x.Date.DayNumber - seedDate.DayNumber) } : x)
            .Where(x => (!startDate.HasValue || x.Date >= startDate) && (!endDate.HasValue || x.Date <= endDate) &&
            (!roomId.HasValue || x.RoomId == roomId)).OrderBy(x => x.Date).ThenBy(x => x.Time).ThenBy(x => x.Id).ToArray();
    }
    public Session? GetSession(int id) { lock (gate) return sessions.Find(x => x.Id == id); }
    public Session AddSession(Session session)
    {
        lock (gate)
        {
            var saved = session with { Id = nextSessionId++ };
            sessions.Add(saved);
            return saved;
        }
    }
    public void UpdateSession(Session session)
    {
        lock (gate) sessions[sessions.FindIndex(x => x.Id == session.Id)] = session;
    }
    public void DeleteSession(int id)
    {
        lock (gate)
        {
            registrations.RemoveAll(x => x.SessionId == id);
            sessions.RemoveAll(x => x.Id == id);
        }
    }

    // Oturum katılımcıları
    public IReadOnlyList<SessionRegistration> GetRegistrations(int sessionId)
    {
        lock (gate) return registrations.Where(x => x.SessionId == sessionId).OrderBy(x => x.Id).ToArray();
    }
    public IReadOnlyDictionary<int, int> CountRegistrations(IReadOnlyList<int> sessionIds)
    {
        lock (gate) return registrations.Where(x => sessionIds.Contains(x.SessionId))
            .GroupBy(x => x.SessionId).ToDictionary(x => x.Key, x => x.Count());
    }
    public IReadOnlyList<(Session Session, int Position)> GetMemberSessions(int memberId)
    {
        lock (gate) return registrations.Where(x => x.MemberId == memberId)
            .Select(own => (Session: sessions.Find(x => x.Id == own.SessionId)!,
                Position: registrations.Count(x => x.SessionId == own.SessionId && x.Id <= own.Id)))
            .OrderByDescending(x => x.Session.Date).ThenBy(x => x.Session.Time).ThenBy(x => x.Session.Id).ToArray();
    }
    public bool HasEarlierRegistration(int memberId, int lessonTypeId, Session before)
        => GetMemberSessions(memberId).Any(x => x.Session.LessonTypeId == lessonTypeId && x.Position <= x.Session.Capacity
            && (x.Session.Date, x.Session.Time).CompareTo((before.Date, before.Time)) < 0);
    public void AddRegistration(int sessionId, int memberId)
    {
        lock (gate)
        {
            if (registrations.Exists(x => x.SessionId == sessionId && x.MemberId == memberId))
                throw new ConflictException("Üye bu oturuma zaten kayıtlı.");
            registrations.Add(new SessionRegistration(nextRegistrationId++, sessionId, memberId));
        }
    }
    public bool DeleteRegistration(int sessionId, int memberId)
    {
        lock (gate) return registrations.RemoveAll(x => x.SessionId == sessionId && x.MemberId == memberId) > 0;
    }

    // Üye ve aylık aidat tutarı
    public IReadOnlyList<Member> GetMembers() { lock (gate) return members.ToArray(); }
    public Member? GetMember(int id) { lock (gate) return members.Find(x => x.Id == id); }
    public Member AddMember(string name)
    {
        lock (gate)
        {
            var member = new Member(nextMemberId++, name, 0);
            members.Add(member);
            return member;
        }
    }
    public void UpdateMemberName(int id, string name)
    {
        lock (gate)
        {
            var index = members.FindIndex(x => x.Id == id);
            members[index] = members[index] with { Name = name };
        }
    }
    public void DeleteMember(int id)
    {
        lock (gate)
        {
            registrations.RemoveAll(x => x.MemberId == id);
            enrollments.RemoveAll(x => x.MemberId == id);
            dues.RemoveAll(x => x.MemberId == id && !x.IsPaid);
            members.RemoveAll(x => x.Id == id);
        }
    }
    public int CountPaidDues(int memberId) { lock (gate) return dues.Count(x => x.MemberId == memberId && x.IsPaid); }
    public void UpdateMonthlyFee(int id, decimal amount)
    {
        lock (gate)
        {
            var index = members.FindIndex(x => x.Id == id);
            members[index] = members[index] with { MonthlyFee = amount };
        }
    }

    // Üye ders kayıtları
    public IReadOnlyList<Enrollment> GetEnrollments(int memberId)
    {
        lock (gate) return enrollments.Where(x => x.MemberId == memberId).ToArray();
    }
    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        lock (gate)
        {
            enrollments.RemoveAll(x => x.MemberId == memberId);
            enrollments.AddRange(lessonTypeIds.Select(id => new Enrollment(memberId, id)));
        }
    }

    // Aylık ödeme kayıtları
    public MembershipDue? GetDue(int memberId, string period)
    {
        lock (gate) return dues.Find(x => x.MemberId == memberId && x.Period == period);
    }
    public void SaveDue(MembershipDue due)
    {
        lock (gate)
        {
            dues.RemoveAll(x => x.MemberId == due.MemberId && x.Period == due.Period);
            dues.Add(due);
        }
    }
    public IReadOnlyList<MembershipDue> GetDues(string? period, bool? isPaid)
    {
        lock (gate) return dues.Where(x => (period is null || x.Period == period) && (isPaid is null || x.IsPaid == isPaid))
            .OrderByDescending(x => x.Period, StringComparer.Ordinal).ThenBy(x => x.MemberId).ToArray();
    }
    public void DeleteDue(int memberId, string period)
    {
        lock (gate) dues.RemoveAll(x => x.MemberId == memberId && x.Period == period);
    }

    // Raporlar
    public RevenueTotals GetRevenueTotals(DateOnly start, DateOnly end, string lastPeriod)
    {
        lock (gate)
        {
            var paid = dues.Where(x => x.IsPaid && x.PaidOn >= start && x.PaidOn <= end).ToArray();
            var pending = dues.Where(x => !x.IsPaid && string.CompareOrdinal(x.Period, lastPeriod) <= 0).ToArray();
            return new RevenueTotals(paid.Sum(x => x.Amount), paid.Length, pending.Sum(x => x.Amount), pending.Length);
        }
    }
    public IReadOnlyList<DailyCollection> GetDailyCollections(DateOnly start, DateOnly end)
    {
        lock (gate) return dues.Where(x => x.IsPaid && x.PaidOn >= start && x.PaidOn <= end)
            .GroupBy(x => x.PaidOn!.Value).Select(x => new DailyCollection(x.Key, x.Sum(y => y.Amount))).ToArray();
    }
    public IReadOnlyList<TrainerWorkload> GetTrainerWorkloads(DateOnly start, DateOnly end)
    {
        lock (gate) return trainers.Select(t => new TrainerWorkload(t.Id, t.Name,
            sessions.Count(x => x.TrainerId == t.Id && x.Date >= start && x.Date <= end), t.HourlyFee)).ToArray();
    }
}
