using System.Linq.Expressions;

namespace OnlineCinema.Repository
{
    public interface IRepository<T> where T : class
    {
        IEnumerable<T> GetAll();
        T? Get(int id);
        void Create(T item);
        void Update(T item);
        void Delete(int id);
        void Delete(string hash);
        IQueryable<T> GetAllQuery();

        IEnumerable<T> Find(Expression<Func<T, bool>> predicate);
    }

}
