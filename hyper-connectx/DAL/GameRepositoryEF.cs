using BLL;

namespace DAL;

public class GameRepositoryEF : IRepository<GameConfiguration, string>
{
    public List<(string id, string)> List()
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