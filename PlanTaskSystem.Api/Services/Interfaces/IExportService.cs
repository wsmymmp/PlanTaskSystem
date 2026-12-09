namespace PlanTaskSystem.Api.Services.Interfaces;

/// <summary>Excel 报表导出（xlsx）</summary>
public interface IExportService
{
    byte[] BuildTasksXlsx(long? projectId);

    byte[] BuildWorklogsXlsx(long? projectId);

    byte[] BuildRisksXlsx(long? projectId);

    byte[] BuildProjectSummaryXlsx();
}
