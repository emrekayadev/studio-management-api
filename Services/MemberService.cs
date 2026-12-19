using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Üye profillerini yönetir; oluşturma veya güncellemede üye adını doğrular.
public class MemberService(IStudioRepository repository)
{
    // Repository'den gelen üye kayıtlarını, ekrana gereken alanları taşıyan DTO'lara çevirir.
    public IReadOnlyList<MemberDto> GetMembers() => repository.GetMembers().Select(ToDto).ToArray();
    public MemberDto GetById(int id) => ToDto(GetRequiredMember(id));
    public MemberDto Create(MemberRequest request) => ToDto(repository.AddMember(InputRules.Name(request.Name, "Üye adı")));

    public MemberDto Update(int id, MemberRequest request)
    {
        GetRequiredMember(id);
        repository.UpdateMemberName(id, InputRules.Name(request.Name, "Üye adı"));
        return GetById(id);
    }

    public void Delete(int id)
    {
        var member = GetRequiredMember(id);
        // Tahsil edilmiş aidat silinirse geçmiş raporların toplamı sessizce değişir; önce bilinçli karar istenir.
        var paidDues = repository.CountPaidDues(id);
        if (paidDues > 0)
            throw new ConflictException(
                $"{member.Name} (#{id}) silinemez: ödenmiş {paidDues} aidat kaydı var ve raporlarda kullanılıyor. Önce Aidatlar ekranından bu kayıtları silin.");
        repository.DeleteMember(id);
    }

    internal Member GetRequiredMember(int id) => repository.GetMember(id) ?? throw new KeyNotFoundException("Üye bulunamadı.");
    private static MemberDto ToDto(Member member) => new(member.Id, member.Name);
}
