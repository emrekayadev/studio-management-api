using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Veri okumak veya yazmak için hangi metotların kullanılacağını tanımlar.
// Servis aynı metotları çağırır; verinin bellekten mi veritabanından mı geldiğini bilmez.
public interface IStudioRepository
{
    // Sınıf, eğitmen ve ders türü
    IReadOnlyList<Room> GetRooms();
    Room? GetRoom(int id);
    Room AddRoom(string name);
    void UpdateRoom(Room room);
    void DeleteRoom(int id);
    IReadOnlyList<Trainer> GetTrainers();
    Trainer? GetTrainer(int id);
    Trainer AddTrainer(string name, decimal hourlyFee);
    void UpdateTrainer(Trainer trainer);
    void DeleteTrainer(int id);
    IReadOnlyList<LessonType> GetLessonTypes();
    LessonType? GetLessonType(int id);
    LessonType AddLessonType(string name, int? prerequisiteId);
    void UpdateLessonType(LessonType lessonType);
    void DeleteLessonType(int id);

    // Silmeden önce sorulan bağlı kayıt sayıları
    int CountSessionsByRoom(int roomId);
    int CountSessionsByTrainer(int trainerId);
    int CountSessionsByLessonType(int lessonTypeId);
    int CountEnrollmentsByLessonType(int lessonTypeId);

    // Ders programı
    IReadOnlyList<Session> GetSessions(DateOnly? startDate = null, DateOnly? endDate = null, int? roomId = null);
    Session? GetSession(int id);
    Session AddSession(Session session);
    void UpdateSession(Session session);
    void DeleteSession(int id);

    // Oturum katılımcıları; listeler kayıt sırasına göre gelir
    IReadOnlyList<SessionRegistration> GetRegistrations(int sessionId);
    IReadOnlyDictionary<int, int> CountRegistrations(IReadOnlyList<int> sessionIds);
    IReadOnlyList<(Session Session, int Position)> GetMemberSessions(int memberId);
    // Üyenin, verilen oturumdan önce başlayan ve bu ders türünden bir oturumda kesin kaydı var mı?
    bool HasEarlierRegistration(int memberId, int lessonTypeId, Session before);
    void AddRegistration(int sessionId, int memberId);
    bool DeleteRegistration(int sessionId, int memberId);

    // Üye ve aylık aidat tutarı
    IReadOnlyList<Member> GetMembers();
    Member? GetMember(int id);
    Member AddMember(string name);
    void UpdateMemberName(int id, string name);
    void DeleteMember(int id);
    int CountPaidDues(int memberId);
    void UpdateMonthlyFee(int id, decimal amount);

    // Üye ders kayıtları
    IReadOnlyList<Enrollment> GetEnrollments(int memberId);
    void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds);

    // Aylık ödeme kayıtları
    MembershipDue? GetDue(int memberId, string period);
    void SaveDue(MembershipDue due);
    IReadOnlyList<MembershipDue> GetDues(string? period, bool? isPaid);
    void DeleteDue(int memberId, string period);

    // Raporlar: toplama işini veri kaynağı yapar, servise yalnızca sonuç gelir
    RevenueTotals GetRevenueTotals(DateOnly start, DateOnly end, string lastPeriod);
    IReadOnlyList<DailyCollection> GetDailyCollections(DateOnly start, DateOnly end);
    IReadOnlyList<TrainerWorkload> GetTrainerWorkloads(DateOnly start, DateOnly end);
}
