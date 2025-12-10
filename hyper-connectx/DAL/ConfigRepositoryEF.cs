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
        var entity = new GameConfigurationEntity
        {
            Name = data.Name,
            BoardWidth = data.BoardWidth,
            BoardHeight = data.BoardHeight,
            WinCondition = data.WinCondition,
            WrapAround = data.WrapAround
        };
        
        _dbContext.GameConfigurations.Add(entity);
        _dbContext.SaveChanges();
        
        return entity.Id.ToString();
    }

    public override GameConfiguration Load(string id)
    {
        var guid = Guid.Parse(id);
        var entity = _dbContext.GameConfigurations.FirstOrDefault(x => x.Id == guid)
            ?? throw new KeyNotFoundException($"GameConfiguration with id {guid} not found");

        return new GameConfiguration
        {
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
        var entity = _dbContext.GameConfigurations.FirstOrDefault(x => x.Id == guid);
        if (entity == null) return;
        
        _dbContext.GameConfigurations.Remove(entity);
        _dbContext.SaveChanges();
    }
}