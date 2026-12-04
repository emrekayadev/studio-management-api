using StudioManagement.Models;

namespace StudioManagement.Repositories;

public class MockStudioRepository : IStudioRepository
{
    public StudioData GetData()
    {
        return new StudioData
        {
        Rooms = ["Salon 1", "Salon 2", "Salon 3"],
            Members = ["Ada", "Can", "Ela", "Mina", "Ali", "Ege", "Su", "Arda", "Nil", "Lara", "Mert", "Ekin"],
            Trainers = ["Ece", "Deniz", "Mert", "İpek"]
        };
}
}
