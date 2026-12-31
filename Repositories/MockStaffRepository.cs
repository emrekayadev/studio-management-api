using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Repositories;

// Memory modunda hesapları bellekte tutar; API kapanınca silinir ve ilk yönetici yeniden oluşturulur.
public class MockStaffRepository : IStaffRepository
{
    private readonly object gate = new();
    private readonly List<Staff> staff = [];
    private readonly Dictionary<string, (int StaffId, DateTime ExpiresAt)> tokens = [];
    private int nextId = 1;

    public IReadOnlyList<Staff> GetStaff() { lock (gate) return staff.ToArray(); }
    public Staff? GetStaffById(int id) { lock (gate) return staff.Find(x => x.Id == id); }
    public Staff? FindByUsername(string username) { lock (gate) return staff.Find(x => x.Username == username); }
    public Staff? AddStaff(Staff item, bool onlyIfEmpty = false)
    {
        lock (gate)
        {
            if (onlyIfEmpty && staff.Count > 0) return null;
            EnsureUnique(item);
            var saved = item with { Id = nextId++ };
            staff.Add(saved);
            return saved;
        }
    }
    public void UpdateStaff(Staff item) { lock (gate) { EnsureUnique(item); Change(item.Id, x => x with { Name = item.Name, Username = item.Username, Role = item.Role, IsActive = item.IsActive }); } }
    public void UpdatePassword(int id, string passwordHash) => Change(id, x => x with { PasswordHash = passwordHash, FailedCount = 0, LockedUntil = null });
    public void DeleteStaff(int id) { lock (gate) { DeleteTokensOf(id); staff.RemoveAll(x => x.Id == id); } }
    public void RecordFailure(int id, int limit, DateTime lockUntil) => Change(id, x => x.FailedCount + 1 >= limit
        ? x with { FailedCount = 0, LockedUntil = lockUntil } : x with { FailedCount = x.FailedCount + 1 });
    public void ClearFailures(int id) => Change(id, x => x with { FailedCount = 0, LockedUntil = null });

    public void AddToken(string tokenHash, int staffId, DateTime expiresAt) { lock (gate) tokens[tokenHash] = (staffId, expiresAt); }
    public Staff? FindByToken(string tokenHash, DateTime now)
    {
        lock (gate) return tokens.TryGetValue(tokenHash, out var token) && token.ExpiresAt > now
            ? staff.Find(x => x.Id == token.StaffId && x.IsActive) : null;
    }
    public void DeleteToken(string tokenHash) { lock (gate) tokens.Remove(tokenHash); }
    public void DeleteTokensOf(int staffId)
    {
        lock (gate) foreach (var key in tokens.Where(x => x.Value.StaffId == staffId).Select(x => x.Key).ToArray()) tokens.Remove(key);
    }

    private void EnsureUnique(Staff item)
    {
        if (staff.Exists(x => x.Id != item.Id && x.Username == item.Username)) throw new ConflictException("Bu kullanıcı adı zaten kullanılıyor.");
    }
    private void Change(int id, Func<Staff, Staff> change)
    {
        lock (gate)
        {
            var index = staff.FindIndex(x => x.Id == id);
            if (index >= 0) staff[index] = change(staff[index]);
        }
    }
}
