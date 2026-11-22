
using Dapper;
using Microsoft.Data.SqlClient;
using RescueRoute.Repositories.Interfaces;

namespace RescueRoute.Repositories
{
    public class StatisticsRepository : IStatisticsRepository
    {
        private readonly string _connectionString;

        public StatisticsRepository(IConfiguration configuration)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");
        }

        public async Task<int> GetOpenRequestsCountAsync()
        {
            using var connection =
                new SqlConnection(_connectionString);

            const string sql = @"
                SELECT COUNT(*)
                FROM EmergencyRequests
                WHERE Status <> @CompletedStatus";

            return await connection.ExecuteScalarAsync<int>(
                sql,
                new { CompletedStatus = "Completed" });
        }
    }
}

