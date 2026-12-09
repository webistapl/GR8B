using System.Linq.Expressions;

namespace Gr8B.Engine
{
    public static class IQueryableExtensions
    {

        public static IQueryable<T> OrderByDynamic<T>(this IQueryable<T> source, string propertyName, string direction)
        {
            var parameter = Expression.Parameter(typeof(T), "x");
            var property = Expression.Property(parameter, propertyName);
            var lambda = Expression.Lambda(property, parameter);
            string method = direction == "OrderBy" ? "OrderBy" : "OrderByDescending";
            var result = Expression.Call(typeof(Queryable), method, new[] { typeof(T), property.Type }, source.Expression, lambda);
            return source.Provider.CreateQuery<T>(result);
        }
    }
}
