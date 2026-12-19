using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Varsayılan aylık aidatı ve her aya ait gerçek ödeme kaydını ayrı yönetir.
public class MembershipFeeService(IStudioRepository repository, MemberService members, StudioClock clock)
{
    public MonthlyFeeDto GetMonthlyFee(int id) => new(id, members.GetRequiredMember(id).MonthlyFee, "TRY");

    // Aylık aidat tutarını değiştirir; örneğin Aralık ayına ait bir ödeme kaydı oluşturmaz.
    public MonthlyFeeDto UpdateMonthlyFee(int id, MonthlyFeeRequest request)
    {
        members.GetRequiredMember(id);
        repository.UpdateMonthlyFee(id, InputRules.Money(request.MonthlyFee, "Aylık aidat"));
        return GetMonthlyFee(id);
    }

    public MembershipDueDto GetDue(int id, string period)
    {
        var member = members.GetRequiredMember(id);
        InputRules.Period(period);
        var due = repository.GetDue(id, period);
        // Kayıt yoksa sadece önerilen tutar gösterilir; ödeme yapılmış sayılmaz.
        return new MembershipDueDto(id, period, due?.Amount ?? member.MonthlyFee,
            due?.IsPaid ?? false, due is not null, "TRY");
    }

    public MembershipDueDto UpdateDue(int id, string period, MembershipDueRequest request)
    {
        members.GetRequiredMember(id);
        InputRules.Period(period);
        var amount = InputRules.Money(request.Amount, "Dönem tutarı");
        if (request.IsPaid is null) throw new ValidationException("isPaid alanı zorunludur.");
        repository.SaveDue(new MembershipDue(id, period, amount, request.IsPaid.Value,
            PaidDate(request.IsPaid.Value, repository.GetDue(id, period))));
        return GetDue(id, period);
    }

    // Aidat takip ekranı: bütün üyelerin kayıtları, isteğe bağlı dönem ve durum filtresiyle.
    public IReadOnlyList<DueListItemDto> GetDues(string? period, bool? isPaid)
    {
        if (!string.IsNullOrEmpty(period)) InputRules.Period(period);
        var names = repository.GetMembers().ToDictionary(x => x.Id, x => x.Name);
        return repository.GetDues(string.IsNullOrEmpty(period) ? null : period, isPaid)
            .Select(x => ToListItem(x, names[x.MemberId])).ToArray();
    }

    public DueListItemDto CreateDue(DueCreateRequest request)
    {
        var member = repository.GetMember(request.MemberId) ?? throw new ValidationException("Seçilen üye mevcut değil.");
        var period = InputRules.Period(request.Period);
        var amount = InputRules.Money(request.Amount, "Aidat tutarı");
        if (repository.GetDue(member.Id, period) is not null)
            throw new ConflictException($"{member.Name} için {period} aidatı zaten kayıtlı. Listeden durumunu değiştirin.");
        var due = new MembershipDue(member.Id, period, amount, request.IsPaid, PaidDate(request.IsPaid, null));
        repository.SaveDue(due);
        return ToListItem(due, member.Name);
    }

    public DueListItemDto UpdateDueStatus(int memberId, string period, DueStatusRequest request)
    {
        var member = members.GetRequiredMember(memberId);
        var due = GetRequiredDue(memberId, period);
        if (request.IsPaid is null) throw new ValidationException("isPaid alanı zorunludur.");
        var updated = due with { IsPaid = request.IsPaid.Value, PaidOn = PaidDate(request.IsPaid.Value, due) };
        repository.SaveDue(updated);
        return ToListItem(updated, member.Name);
    }

    public void DeleteDue(int memberId, string period)
    {
        GetRequiredDue(memberId, period);
        repository.DeleteDue(memberId, period);
    }

    private MembershipDue GetRequiredDue(int memberId, string period)
        => repository.GetDue(memberId, InputRules.Period(period)) ?? throw new KeyNotFoundException("Aidat kaydı bulunamadı.");

    // Zaten ödenmiş kayıt tekrar kaydedilirse ilk tahsilat günü korunur; "bekliyor"a dönerse silinir.
    private DateOnly? PaidDate(bool isPaid, MembershipDue? existing) => isPaid ? existing?.PaidOn ?? clock.Today : null;

    private static DueListItemDto ToListItem(MembershipDue due, string member)
        => new(due.MemberId, member, due.Period, due.Amount, due.IsPaid, due.PaidOn);
}
