using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Eğitmenleri ve saatlik ücretlerini yönetir; programda dersi olan eğitmen silinemez.
public class TrainerService(IStudioRepository repository)
{
    public IReadOnlyList<TrainerDto> GetTrainers(bool includeFees) => repository.GetTrainers()
        .Select(x => new TrainerDto(x.Id, x.Name, includeFees ? x.HourlyFee : null)).ToArray();
    public TrainerDto GetById(int id) => ToDto(GetRequiredTrainer(id));

    // İki eğitmen aynı ada sahip olabilir; bu yüzden ad tekrarı engellenmez, kayıtlar Id ile ayrılır.
    public TrainerDto Create(TrainerRequest request) => ToDto(repository.AddTrainer(
        InputRules.Name(request.Name, "Eğitmen adı"), InputRules.Money(request.HourlyFee, "Saatlik ücret")));

    public TrainerDto Update(int id, TrainerRequest request)
    {
        GetRequiredTrainer(id);
        repository.UpdateTrainer(new Trainer(id,
            InputRules.Name(request.Name, "Eğitmen adı"), InputRules.Money(request.HourlyFee, "Saatlik ücret")));
        return GetById(id);
    }

    public void Delete(int id)
    {
        var trainer = GetRequiredTrainer(id);
        var sessions = repository.CountSessionsByTrainer(id);
        if (sessions > 0)
            throw new ConflictException(
                $"{trainer.Name} silinemez: bu eğitmene bağlı {sessions} oturum var. Önce oturumlara başka eğitmen atayın veya oturumları silin.");
        repository.DeleteTrainer(id);
    }

    public TrainerFeeDto GetTrainerFee(int id)
    {
        var trainer = GetRequiredTrainer(id);
        return new TrainerFeeDto(trainer.Id, trainer.HourlyFee, "TRY");
    }

    public TrainerFeeDto UpdateTrainerFee(int id, TrainerFeeRequest request)
    {
        var trainer = GetRequiredTrainer(id);
        var amount = InputRules.Money(request.HourlyFee, "Saatlik ücret");
        repository.UpdateTrainer(trainer with { HourlyFee = amount });
        return GetTrainerFee(id);
    }

    private Trainer GetRequiredTrainer(int id)
        => repository.GetTrainer(id) ?? throw new KeyNotFoundException("Eğitmen bulunamadı.");
    private static TrainerDto ToDto(Trainer trainer) => new(trainer.Id, trainer.Name, trainer.HourlyFee);
}
