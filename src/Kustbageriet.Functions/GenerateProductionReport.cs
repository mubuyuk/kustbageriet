using System.Globalization;
using System.Text.Json;
using Kustbageriet.Functions.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Kustbageriet.Functions;

public class GenerateProductionReport(
    ILogger<GenerateProductionReport> logger,
    IProductionReportRepository repository)
{
    [Function("GenerateProductionReport")]
    public async Task<IActionResult> Run(
        [HttpTrigger(
            AuthorizationLevel.Function,
            "post",
            Route = "production-report")]
        HttpRequest req,
        CancellationToken cancellationToken)
    {
        ProductionReportRequest? request;

        try
        {
            request = await req.ReadFromJsonAsync<ProductionReportRequest>(
                cancellationToken);
        }
        catch (JsonException)
        {
            return new BadRequestObjectResult("Invalid JSON.");
        }
        catch (InvalidOperationException)
        {
            return new BadRequestObjectResult("Expected JSON request body.");
        }

        if (!DateOnly.TryParseExact(
            request?.PickupDate,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var pickupDate))
        {
            return new BadRequestObjectResult(
                "pickupDate must be a valid date in yyyy-MM-dd format.");
        }

        logger.LogInformation(
            "Production report requested for {PickupDate}",
            pickupDate);

        IReadOnlyList<ProductionReportLine> lines;

        try
        {
            lines = await repository.GetProductionLinesAsync(
                pickupDate,
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(
                ex,
                "Failed to retrieve production report data for {PickupDate}",
                pickupDate);

            return new ObjectResult(
                "Failed to retrieve production report data.")
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };
        }

        logger.LogInformation(
            "Retrieved {ProductCount} product lines for {PickupDate}",
            lines.Count,
            pickupDate);

        // Temporary JSON response; CSV/Blob output comes later.
        return new OkObjectResult(new
        {
            pickupDate = pickupDate.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture),
            productCount = lines.Count,
            products = lines
        });
    }
}
