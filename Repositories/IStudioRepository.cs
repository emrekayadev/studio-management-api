using StudioManagement.Models;

namespace StudioManagement.Repositories;

public interface IStudioRepository
{
    StudioData GetData();
}