using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Programı filtreler; oturumun tarihini, ilişkili kayıtlarını ve salon/eğitmen çakışmasını doğrular.
public class SessionService(IStudioRepository repository, StudioClock clock)
{
    // Bütün dersler bir saat kabul edilir; çakışma kontrolü bu süreye göre yapılır.
    private static readonly TimeSpan SessionLength = TimeSpan.FromHours(1);

    public IReadOnlyList<TodaySessionDto> GetToday()
    {
        return ToDtos(repository.GetSessions(clock.Today, clock.Today))
            .Select(x => new TodaySessionDto(x.Id, x.Time, x.Lesson, x.Room, x.Trainer))
            .ToArray();
    }

    public IReadOnlyList<SessionDto> GetSessions(DateOnly? date, int? roomId, DateOnly? startDate = null, DateOnly? endDate = null)
    {
        if (roomId.HasValue && roomId <= 0)
            throw new ValidationException("Salon kimliği pozitif olmalıdır.");
        if (startDate > endDate)
            throw new ValidationException("Başlangıç tarihi bitiş tarihinden sonra olamaz.");
        if (roomId.HasValue && repository.GetRoom(roomId.Value) is null)
            throw new KeyNotFoundException("Salon bulunamadı.");
        return ToDtos(repository.GetSessions(date ?? startDate, date ?? endDate, roomId));
    }

    public SessionDto GetById(int id) => ToDtos([GetRequiredSession(id)]).Single();

    public SessionDto Create(SessionRequest request)
    {
        var saved = repository.AddSession(ValidateAndMap(0, request));
        return GetById(saved.Id);
    }

    public SessionDto Update(int id, SessionRequest request)
    {
        GetRequiredSession(id);
        repository.UpdateSession(ValidateAndMap(id, request));
        return GetById(id);
    }

    // Oturum silinince yalnızca o oturumun katılımcı kayıtları gider; üyeler ve ders türü seçimleri kalır.
    public void Delete(int id)
    {
        GetRequiredSession(id);
        repository.DeleteSession(id);
    }

    internal Session GetRequiredSession(int id)
        => repository.GetSession(id) ?? throw new KeyNotFoundException("Oturum bulunamadı.");

    // Adlar ve sayılar liste başına bir kez okunur. Satır başına sorgu atılsaydı
    // 50 oturumluk program Supabase'e 150'den fazla istek gönderirdi (N+1 sorunu).
    internal IReadOnlyList<SessionDto> ToDtos(IReadOnlyList<Session> sessions)
    {
        if (sessions.Count == 0) return [];
        var lessons = repository.GetLessonTypes().ToDictionary(x => x.Id, x => x.Name);
        var rooms = repository.GetRooms().ToDictionary(x => x.Id, x => x.Name);
        var trainers = repository.GetTrainers().ToDictionary(x => x.Id, x => x.Name);
        var counts = repository.CountRegistrations(sessions.Select(x => x.Id).ToArray());
        return sessions.Select(session =>
        {
            var total = counts.GetValueOrDefault(session.Id);
            var registered = Math.Min(total, session.Capacity);
            return new SessionDto(session.Id, session.Date, session.Time.ToString("HH.mm", CultureInfo.InvariantCulture),
                session.LessonTypeId, lessons[session.LessonTypeId], session.RoomId, rooms[session.RoomId],
                session.TrainerId, trainers[session.TrainerId], session.Capacity, registered, total - registered);
        }).ToArray();
    }

    private Session ValidateAndMap(int id, SessionRequest request)
    {
        if (request.Date is null || request.Date == DateOnly.MinValue)
            throw new ValidationException("Geçerli bir tarih girin (yyyy-MM-dd).");
        if (!TimeOnly.TryParseExact(request.Time, "HH.mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new ValidationException("Saat HH.mm biçiminde olmalıdır; örnek: 17.00.");
        if (repository.GetLessonType(request.LessonTypeId) is null)
            throw new ValidationException("Seçilen ders türü mevcut değil.");
        var room = repository.GetRoom(request.RoomId) ?? throw new ValidationException("Seçilen salon mevcut değil.");
        var trainer = repository.GetTrainer(request.TrainerId) ?? throw new ValidationException("Seçilen eğitmen mevcut değil.");

        foreach (var other in repository.GetSessions(request.Date, request.Date).Where(x => x.Id != id))
        {
            if ((other.Time.ToTimeSpan() - time.ToTimeSpan()).Duration() >= SessionLength) continue;
            var otherTime = other.Time.ToString("HH.mm", CultureInfo.InvariantCulture);
            if (other.RoomId == room.Id)
                throw new ConflictException($"{room.Name} bu saatte dolu: {otherTime} oturumuyla çakışıyor.");
            if (other.TrainerId == trainer.Id)
                throw new ConflictException($"{trainer.Name} bu saatte başka bir derste: {otherTime} oturumuyla çakışıyor.");
        }
        return new Session(id, request.Date.Value, time, request.LessonTypeId, room.Id, trainer.Id, request.Capacity);
    }
}
