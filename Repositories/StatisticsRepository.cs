using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using RescueRoute.Repositories.Interfaces;

namespace RescueRoute.Repositories
{
    public class StatisticsRepository : IStatisticsRepository
    {
        private readonly string _connectionString;
        private readonly IMemoryCache _cache;

        public const string CacheKey = "OpenRequestsCount";

        public StatisticsRepository(
            IConfiguration configuration,
            IMemoryCache cache)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _cache = cache;
        }

        public async Task<int> GetOpenRequestsCountAsync()
        {
            if (_cache.TryGetValue(CacheKey, out int count))
            {
                return count;
            }

            using var connection =
                new SqlConnection(_connectionString);

            const string sql = @"
                SELECT COUNT(*)
                FROM EmergencyRequests
                WHERE Status <> @CompletedStatus";

            count = await connection.ExecuteScalarAsync<int>(
                sql,
                new { CompletedStatus = "Completed" });

            _cache.Set(CacheKey, count, TimeSpan.FromMinutes(5));

            return count;
        }
    }
}