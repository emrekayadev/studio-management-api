using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

public class DashboardService(IStudioRepository repository)
{
    public DashboardSummaryDto GetSummary()
    {
        var data = repository.GetData();
        return new DashboardSummaryDto
 {
     Rooms = data.Rooms.Length,
     Members = data.Members.Length,
     Trainers = data.Trainers.Length
     };
}
}

