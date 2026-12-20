using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Çalışan hesapları ve açık girişler. Token'ın kendisi değil SHA-256 özeti saklanır.
public interface IStaffRepository
{
    IReadOnlyList<Staff> GetStaff();
    Staff? GetStaffById(int id);
    Staff? FindByUsername(string username);
    Staff? AddStaff(Staff staff, bool onlyIfEmpty = false);
    void UpdateStaff(Staff staff);
    void UpdatePassword(int id, string passwordHash);
    void DeleteStaff(int id);
    void RecordFailure(int id, int limit, DateTime lockUntil);
    void ClearFailures(int id);

    void AddToken(string tokenHash, int staffId, DateTime expiresAt);
    Staff? FindByToken(string tokenHash, DateTime now);
    void DeleteToken(string tokenHash);
    void DeleteTokensOf(int staffId);
}
