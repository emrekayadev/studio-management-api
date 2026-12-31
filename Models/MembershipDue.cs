namespace StudioManagement.Models;

// Üyenin bir aya ait aidatı. PaidOn yalnızca ödenmiş kayıtta doludur ve
// raporun tahsilatı hangi haftaya/aya yazacağını belirler.
public record MembershipDue(
    int MemberId,
    string Period,
    decimal Amount,
    bool IsPaid,
    DateOnly? PaidOn = null);
