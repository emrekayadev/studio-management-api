using StudioManagement.DTOs;

namespace StudioManagement.Services;

// Tanıtım sayfasının verisi: dersler ve önümüzdeki yedi günün programı. Kişisel bilgi ve ücret içermez.
public class PublicProgramService(LessonTypeService lessons, SessionService sessions, StudioClock clock)
{
    public PublicProgramDto GetProgram() => new(
        lessons.GetLessonTypes().Select(x => new PublicLessonDto(x.Name, x.Prerequisite)).ToArray(),
        sessions.GetSessions(null, null, clock.Today, clock.Today.AddDays(6))
            .Select(x => new PublicSessionDto(x.Date, x.Time, x.Lesson, x.Room, x.Registered < x.Capacity)).ToArray());
}
