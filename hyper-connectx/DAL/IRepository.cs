namespace DAL;

public interface IRepository<TData, TListItem>
{
    List<TListItem> List();
    string Save(TData data);
    TData Load(string id);
    void Delete(string id);
}