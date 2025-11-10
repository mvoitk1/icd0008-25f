using BLL;

namespace DAL;

public class ConfigRepositoryEF : IRepository<GameConfiguration, string>
{
    private readonly AppDbContext _dbContext;
    
    public ConfigRepositoryEF(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public List<string> List()
    {
        throw new NotImplementedException();
    }

    public string Save(GameConfiguration data)
    {
        throw new NotImplementedException();
    }

    public GameConfiguration Load(string id)
    {
        throw new NotImplementedException();
    }

    public void Delete(string id)
    {
        throw new NotImplementedException();
    }
}