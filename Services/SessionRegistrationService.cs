using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Üyeyi belirli bir oturuma kaydeder, yanlış kaydı kaldırır ve bekleme listesini hesaplar.
// Bekleme durumu saklanmaz: kayıt sırası kontenjanı aşanlar beklemededir. Bu yüzden biri
// çıkarıldığında sıradaki üye ek bir güncelleme yapılmadan kesin kayda geçer.
public class SessionRegistrationService(IStudioRepository repository, SessionService sessions, MemberService members)
{
    public SessionMembersDto GetMembers(int sessionId)
    {
        var session = sessions.GetRequiredSession(sessionId);
        var names = repository.GetMembers().ToDictionary(x => x.Id, x => x.Name);
        var list = repository.GetRegistrations(sessionId)
            .Select((x, index) => new SessionMemberDto(x.MemberId, names[x.MemberId], index >= session.Capacity))
            .ToArray();
        return new SessionMembersDto(sessionId, session.Capacity, list);
    }

    public SessionMembersDto Add(int sessionId, SessionMemberRequest request)
    {
        sessions.GetRequiredSession(sessionId);
        var member = repository.GetMember(request.MemberId) ?? throw new ValidationException("Seçilen üye mevcut değil.");
        if (repository.GetRegistrations(sessionId).Any(x => x.MemberId == member.Id))
            throw new ConflictException($"{member.Name} bu oturuma zaten kayıtlı.");
        repository.AddRegistration(sessionId, member.Id);
        return GetMembers(sessionId);
    }

    // Yalnızca üye–oturum eşleşmesi silinir; üye, oturum ve diğer kayıtlar yerinde kalır.
    public SessionMembersDto Remove(int sessionId, int memberId)
    {
        sessions.GetRequiredSession(sessionId);
        members.GetRequiredMember(memberId);
        if (!repository.DeleteRegistration(sessionId, memberId))
            throw new KeyNotFoundException("Bu üyenin bu oturumda kaydı yok.");
        return GetMembers(sessionId);
    }

    public IReadOnlyList<MemberSessionDto> GetMemberSessions(int memberId)
    {
        members.GetRequiredMember(memberId);
        var own = repository.GetMemberSessions(memberId);
        var dtos = sessions.ToDtos(own.Select(x => x.Session).ToArray());
        return dtos.Select((dto, i) => new MemberSessionDto(dto, own[i].Position > dto.Capacity)).ToArray();
    }
}
