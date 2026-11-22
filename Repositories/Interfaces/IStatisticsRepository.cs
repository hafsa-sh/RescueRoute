namespace RescueRoute.Repositories.Interfaces
{
    public interface IStatisticsRepository
    {
        Task<int> GetOpenRequestsCountAsync();
    }
}
