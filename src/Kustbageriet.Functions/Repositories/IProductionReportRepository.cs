namespace Kustbageriet.Functions.Repositories;

public interface IProductionReportRepository
{
    Task<IReadOnlyList<ProductionReportLine>> GetProductionLinesAsync(
        DateOnly pickupDate,
        CancellationToken cancellationToken = default);
}
