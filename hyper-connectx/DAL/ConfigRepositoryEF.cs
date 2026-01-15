using BLL;
using DAL.Entities;

namespace DAL;

public class ConfigRepositoryEF : IRepository<GameConfiguration, string>
{
    private readonly AppDbContext _dbContext;
    
    public ConfigRepositoryEF(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public override List<(string id, string)> List()
    {
        var res = new List<(string id, string description)>();
        foreach (var dbConf in _dbContext.GameConfigurations)
        {
            res.Add(
                (
                    dbConf.Id.ToString(),
                    dbConf.Name
                )
            );
        }

        return res;
    }

    public override string Save(GameConfiguration data)
    {
        // If Id is provided, try to update existing; otherwise create new
        GameConfigurationEntity entity;

        if (data.Id != Guid.Empty)
        {
            entity = _dbContext.GameConfigurations.FirstOrDefault(x => x.Id == data.Id)
                     ?? new GameConfigurationEntity { Id = data.Id };

            if (_dbContext.Entry(entity).State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            {
                _dbContext.GameConfigurations.Add(entity);
            }
        }
        else
        {
            entity = new GameConfigurationEntity();
            _dbContext.GameConfigurations.Add(entity);
        }

        entity.Name = data.Name;
        entity.BoardWidth = data.BoardWidth;
        entity.BoardHeight = data.BoardHeight;
        entity.WinCondition = data.WinCondition;
        entity.WrapAround = data.WrapAround;

        _dbContext.SaveChanges();

        // Ensure BLL model keeps the Id in sync with the database
        data.Id = entity.Id;

        return entity.Id.ToString();
    }

    public override GameConfiguration Load(string id)
    {
        var guid = Guid.Parse(id);
        var entity = _dbContext.GameConfigurations.FirstOrDefault(x => x.Id == guid)
            ?? throw new KeyNotFoundException($"GameConfiguration with id {guid} not found");

        return new GameConfiguration
        {
            Id = entity.Id,
            Name = entity.Name,
            BoardWidth = entity.BoardWidth,
            BoardHeight = entity.BoardHeight,
            WinCondition = entity.WinCondition,
            WrapAround = entity.WrapAround
        };
    }

    public override void Delete(string id)
    {
        var guid = Guid.Parse(id);

        // Prevent FK constraint violations: configurations are referenced by Games.
        // We default all relationships to Restrict in AppDbContext, so deletion must be blocked
        // (or handled via explicit cascade rules, which we do not want for configs).
        var isInUse = _dbContext.Games.Any(g => g.ConfigurationId == guid);
        if (isInUse)
        {
            throw new InvalidOperationException("Cannot delete configuration: it is used by one or more games.");
        }

        var entity = _dbContext.GameConfigurations.FirstOrDefault(x => x.Id == guid);
        if (entity == null) return;

        _dbContext.GameConfigurations.Remove(entity);
        _dbContext.SaveChanges();
    }
}