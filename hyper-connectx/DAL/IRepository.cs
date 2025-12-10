namespace DAL;

public abstract class IRepository<TData, TListItem>
{
    public abstract List<(string id, TListItem)> List();
    public abstract string Save(TData data);
    public abstract TData Load(string id);
    public abstract void Delete(string id);
}