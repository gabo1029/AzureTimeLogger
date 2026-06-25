using AzureLogger.Models;

namespace AzureLogger.Logics
{
    public interface IAzureDevOpsManager
    {
        Task<SprintEntity> GetSprintDataWithWorkItemsAsync(MethodControl methodControl);

        Task GetCompletedHoursChartDataAsync(SprintEntity sprintEntity);
    }
}