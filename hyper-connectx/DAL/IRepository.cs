namespace DAL;

public interface IRepository<T>
{
    List<string> List();
    string Save(T data);
    T Load(string id);
    void Delete(string id);
}