using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Varsayılan aylık aidatı ve her aya ait gerçek ödeme kaydını ayrı yönetir.
public class MembershipFeeService(IStudioRepository repository, MemberService members)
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
        repository.SaveDue(new MembershipDue(id, period, amount, request.IsPaid.Value));
        return GetDue(id, period);
    }
}
