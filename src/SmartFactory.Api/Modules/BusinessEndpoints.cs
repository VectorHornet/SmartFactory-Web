using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SmartFactory.Contracts.Business;
using SmartFactory.Domain.Common;
using SmartFactory.Infrastructure.Services;

namespace SmartFactory.Api.Modules;

public static class BusinessEndpoints
{
    public static void MapBusinessEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api/v1");
        var productionLookup = Any("production.read", "quality.read", "vision.execute");
        var imageRead = Any("vision.read", "quality.read", "trace.read");
        api.MapGet("/business/options", (BusinessOptionsService s, CancellationToken ct) => s.GetAsync(ct)).RequireAuthorization("masterdata.read");
        api.MapGet("/work-orders", (HttpRequest r, MesService s, CancellationToken ct) => s.ListAsync(Query(r), Text(r, "status"), Id(r, "productId"), Id(r, "lineId"), Date(r, "from"), Date(r, "to"), ct, Id(r, "factoryId"), Id(r, "workshopId"))).RequireAuthorization(productionLookup);
        api.MapPost("/work-orders", (WorkOrderRequest b, HttpRequest r, MesService s, CancellationToken ct) => s.SaveAsync(null, b, Key(r), ct)).RequireAuthorization("production.plan");
        api.MapGet("/work-orders/{id:guid}", (Guid id, MesService s, CancellationToken ct) => s.GetAsync(id, ct)).RequireAuthorization(productionLookup);
        api.MapPut("/work-orders/{id:guid}", (Guid id, WorkOrderRequest b, HttpRequest r, MesService s, CancellationToken ct) => s.SaveAsync(id, b, Key(r), ct)).RequireAuthorization("production.plan");
        api.MapGet("/work-orders/{id:guid}/steps", (Guid id, MesService s, CancellationToken ct) => s.StepsAsync(id, ct)).RequireAuthorization(productionLookup);
        foreach (var action in new[] { "publish", "pause", "resume", "complete", "cancel" })
        {
            var operation = action;
            api.MapPost("/work-orders/{id:guid}/" + action, (Guid id, ChangeRequest b, HttpRequest r, MesService s, CancellationToken ct) => s.TransitionAsync(id, operation, b, Key(r), ct)).RequireAuthorization("production.plan");
        }
        api.MapGet("/work-orders/import-template", () => Results.Text(MesService.CsvTemplate, "text/csv; charset=utf-8")).RequireAuthorization("production.plan");
        api.MapPost("/work-orders/import", (CsvImportRequest b, HttpRequest r, MesService s, CancellationToken ct) => s.ImportAsync(b, Key(r), ct)).RequireAuthorization("production.plan");
        api.MapPost("/work-orders/{id:guid}/dispatch", (Guid id, DispatchRequest b, HttpRequest r, MesService s, CancellationToken ct) => s.DispatchAsync(id, b, Key(r), ct)).RequireAuthorization("production.plan");
        api.MapGet("/work-orders/{id:guid}/dispatch", (Guid id, HttpRequest r, MesService s, CancellationToken ct) => s.DispatchesAsync(Query(r), id, ct)).RequireAuthorization(productionLookup);
        api.MapGet("/dispatches", (HttpRequest r, MesService s, CancellationToken ct) => s.DispatchesAsync(Query(r), Id(r, "workOrderId"), ct)).RequireAuthorization(productionLookup);
        api.MapPost("/operations/start", (StartOperationRequest b, HttpRequest r, MesService s, CancellationToken ct) => s.StartAsync(b, Key(r), ct)).RequireAuthorization("production.execute");
        api.MapGet("/operations", (HttpRequest r, MesService s, CancellationToken ct) => s.OperationsAsync(Query(r), false, Id(r, "workOrderId"), Text(r, "trackingCode"), Id(r, "stationId"), Id(r, "productId"), Id(r, "stepId"), ct)).RequireAuthorization(productionLookup);
        api.MapGet("/operations/{id:guid}", (Guid id, MesService s, CancellationToken ct) => s.OperationAsync(id, ct)).RequireAuthorization(productionLookup);
        api.MapGet("/wip", (HttpRequest r, MesService s, CancellationToken ct) => s.OperationsAsync(Query(r), true, Id(r, "workOrderId"), Text(r, "trackingCode"), Id(r, "stationId"), Id(r, "productId"), Id(r, "stepId"), ct)).RequireAuthorization(productionLookup);
        api.MapPost("/production-reports", (ProductionReportRequest b, HttpRequest r, MesService s, CancellationToken ct) => s.ReportAsync(b, Key(r), ct)).RequireAuthorization("production.execute");
        api.MapGet("/production-reports", (HttpRequest r, MesService s, CancellationToken ct) => s.ReportsAsync(Query(r), Id(r, "workOrderId"), ct)).RequireAuthorization("production.read");

        api.MapGet("/devices", (HttpRequest r, DeviceService s, CancellationToken ct) => s.ListAsync(Query(r), Text(r, "state"), Id(r, "stationId"), ct)).RequireAuthorization("devices.read");
        api.MapGet("/devices/{id:guid}", (Guid id, DeviceService s, CancellationToken ct) => s.GetAsync(id, ct)).RequireAuthorization("devices.read");
        api.MapPost("/devices", (DeviceRequest b, HttpRequest r, DeviceService s, CancellationToken ct) => s.SaveAsync(null, b, Key(r), ct)).RequireAuthorization("devices.manage");
        api.MapPut("/devices/{id:guid}", (Guid id, DeviceRequest b, HttpRequest r, DeviceService s, CancellationToken ct) => s.SaveAsync(id, b, Key(r), ct)).RequireAuthorization("devices.manage");
        api.MapGet("/devices/{id:guid}/tags", (Guid id, HttpRequest r, DeviceService s, CancellationToken ct) => s.TagsPageAsync(id, Query(r), ct)).RequireAuthorization("devices.read");
        api.MapPost("/devices/{id:guid}/tags", (Guid id, DeviceTagRequest b, HttpRequest r, DeviceService s, CancellationToken ct) => s.SaveTagAsync(id, null, b, Key(r), ct)).RequireAuthorization("devices.manage");
        api.MapPut("/devices/{id:guid}/tags/{tagId:guid}", (Guid id, Guid tagId, DeviceTagRequest b, HttpRequest r, DeviceService s, CancellationToken ct) => s.SaveTagAsync(id, tagId, b, Key(r), ct)).RequireAuthorization("devices.manage");
        api.MapGet("/devices/configuration", (DeviceService s, CancellationToken ct) => s.ConfigurationAsync(ct)).RequireAuthorization("devices.ingest");
        api.MapPost("/devices/{id:guid}/connection-test", (Guid id, HttpRequest r, DeviceService s, CancellationToken ct) => s.ConnectionTestAsync(id, Key(r), ct)).RequireAuthorization("devices.manage");
        api.MapPost("/devices/{id:guid}/heartbeat", (Guid id, HeartbeatRequest b, HttpRequest r, DeviceService s, CancellationToken ct) => s.HeartbeatAsync(id, b, Key(r), ct)).RequireAuthorization("devices.ingest");
        api.MapPost("/telemetry/batch", (TelemetryBatchRequest b, HttpRequest r, DeviceService s, CancellationToken ct) => s.IngestTelemetryAsync(b, Key(r), ct)).RequireAuthorization("devices.ingest");
        api.MapPost("/device-events/batch", (DeviceEventBatchRequest b, HttpRequest r, DeviceService s, CancellationToken ct) => s.IngestEventsAsync(b, Key(r), ct)).RequireAuthorization("devices.ingest");
        api.MapGet("/device-events", (HttpRequest r, DeviceService s, CancellationToken ct) => s.EventsAsync(Query(r), Id(r, "deviceId"), Text(r, "level"), Text(r, "state"), Date(r, "from"), Date(r, "to"), ct)).RequireAuthorization("devices.read");
        api.MapGet("/devices/{id:guid}/events", (Guid id, HttpRequest r, DeviceService s, CancellationToken ct) => s.EventsAsync(Query(r), id, Text(r, "level"), Text(r, "state"), Date(r, "from"), Date(r, "to"), ct)).RequireAuthorization("devices.read");
        api.MapGet("/devices/{id:guid}/telemetry", (Guid id, HttpRequest r, DeviceService s, CancellationToken ct) => s.TelemetryAsync(id, Query(r), Text(r, "tagCode"), Date(r, "from"), Date(r, "to"), ct)).RequireAuthorization("devices.read");
        api.MapPost("/device-events/{id:guid}/acknowledge", (Guid id, ChangeRequest b, HttpRequest r, DeviceService s, CancellationToken ct) => s.HandleEventAsync(id, false, b, Key(r), ct)).RequireAuthorization("devices.manage");
        api.MapPost("/device-events/{id:guid}/close", (Guid id, ChangeRequest b, HttpRequest r, DeviceService s, CancellationToken ct) => s.HandleEventAsync(id, true, b, Key(r), ct)).RequireAuthorization("devices.manage");

        api.MapGet("/vision/stations", (HttpRequest r, VisionService s, CancellationToken ct) => s.StationsAsync(Query(r), ct)).RequireAuthorization("vision.read");
        api.MapPost("/vision/stations", (VisionStationRequest b, HttpRequest r, VisionService s, CancellationToken ct) => s.SaveStationAsync(null, b, Key(r), ct)).RequireAuthorization("vision.manage");
        api.MapPut("/vision/stations/{id:guid}", (Guid id, VisionStationRequest b, HttpRequest r, VisionService s, CancellationToken ct) => s.SaveStationAsync(id, b, Key(r), ct)).RequireAuthorization("vision.manage");
        api.MapGet("/vision/cameras", (HttpRequest r, VisionService s, CancellationToken ct) => s.CamerasAsync(Query(r), ct)).RequireAuthorization("vision.read");
        api.MapPost("/vision/cameras", (CameraRequest b, HttpRequest r, VisionService s, CancellationToken ct) => s.SaveCameraAsync(null, b, Key(r), ct)).RequireAuthorization("vision.manage");
        api.MapPut("/vision/cameras/{id:guid}", (Guid id, CameraRequest b, HttpRequest r, VisionService s, CancellationToken ct) => s.SaveCameraAsync(id, b, Key(r), ct)).RequireAuthorization("vision.manage");
        api.MapGet("/vision/recipes", (HttpRequest r, VisionService s, CancellationToken ct) => s.RecipesAsync(Query(r), Id(r, "productId"), ct)).RequireAuthorization("vision.read");
        api.MapPost("/vision/recipes", (RecipeRequest b, HttpRequest r, VisionService s, CancellationToken ct) => s.SaveRecipeAsync(null, b, Key(r), ct)).RequireAuthorization("vision.manage");
        api.MapPut("/vision/recipes/{id:guid}", (Guid id, RecipeRequest b, HttpRequest r, VisionService s, CancellationToken ct) => s.SaveRecipeAsync(id, b, Key(r), ct)).RequireAuthorization("vision.manage");
        api.MapGet("/vision/recipes/{id:guid}/versions", (Guid id, VisionService s, CancellationToken ct) => s.VersionsAsync(id, ct)).RequireAuthorization("vision.read");
        api.MapPost("/vision/recipes/{id:guid}/versions", (Guid id, RecipeVersionRequest b, HttpRequest r, VisionService s, CancellationToken ct) => s.SaveVersionAsync(id, null, b, Key(r), ct)).RequireAuthorization("vision.manage");
        api.MapPut("/vision/recipes/{id:guid}/versions/{number:int}", (Guid id, int number, RecipeVersionRequest b, HttpRequest r, VisionService s, CancellationToken ct) => s.SaveVersionAsync(id, number, b, Key(r), ct)).RequireAuthorization("vision.manage");
        api.MapPost("/vision/recipes/{id:guid}/versions/{number:int}/publish", (Guid id, int number, ChangeRequest b, HttpRequest r, VisionService s, CancellationToken ct) => s.PublishAsync(id, number, b, Key(r), ct)).RequireAuthorization("vision.manage");
        api.MapPost("/vision/images", UploadImageAsync).DisableAntiforgery().RequireAuthorization("vision.execute");
        api.MapGet("/vision/images/{id:guid}", async (Guid id, VisionService s, CancellationToken ct) =>
        {
            var result = await s.ReadImageAsync(id, ct); return Results.File(result.Bytes, result.ContentType);
        }).RequireAuthorization(imageRead);
        api.MapPost("/vision/inspections", (InspectionRequest b, HttpContext c, VisionService s, CancellationToken ct) =>
            s.SubmitAsync(b, Key(c.Request), c.User.HasClaim("permission", "vision.manage"), ct)).RequireAuthorization("vision.execute");
        api.MapGet("/vision/inspections", (HttpRequest r, VisionService s, CancellationToken ct) => s.InspectionsAsync(Query(r), Text(r, "status"), Id(r, "workOrderId"), Text(r, "trackingCode"), Id(r, "stationId"), Text(r, "defectCode"), Date(r, "from"), Date(r, "to"), ct)).RequireAuthorization("vision.read");
        api.MapGet("/vision/inspections/{id:guid}", (Guid id, VisionService s, CancellationToken ct) => s.InspectionAsync(id, ct)).RequireAuthorization(imageRead);

        api.MapGet("/qms/inspections", (HttpRequest r, QualityService s, CancellationToken ct) => s.ListAsync(Query(r), Id(r, "workOrderId"), Text(r, "trackingCode"), Text(r, "reviewStatus"), Date(r, "from"), Date(r, "to"), ct, Text(r, "status") ?? Text(r, "result"))).RequireAuthorization("quality.read");
        api.MapGet("/qms/inspections/{id:guid}", (Guid id, QualityService s, CancellationToken ct) => s.GetAsync(id, ct)).RequireAuthorization("quality.read");
        api.MapPost("/qms/inspections", (ManualInspectionRequest b, HttpRequest r, QualityService s, CancellationToken ct) => s.ManualAsync(b, Key(r), ct)).RequireAuthorization("quality.review");
        api.MapPost("/qms/inspections/{id:guid}/disposition", (Guid id, DispositionRequest b, HttpContext c, QualityService s, CancellationToken ct) => s.DisposeAsync(id, b, c.User.HasClaim("permission", "quality.release"), Key(c.Request), ct)).RequireAuthorization("quality.review");
        api.MapGet("/qms/inspections/{id:guid}/dispositions", (Guid id, QualityService s, CancellationToken ct) => s.DispositionsAsync(id, ct)).RequireAuthorization("quality.read");
        api.MapGet("/trace/{trackingCode}", (string trackingCode, QualityService s, CancellationToken ct) => s.TraceAsync(trackingCode, ct)).RequireAuthorization("trace.read");
        api.MapGet("/qms/analysis", (HttpRequest r, QualityService s, CancellationToken ct) => s.AnalysisAsync(Query(r), Text(r, "groupBy"), Id(r, "productId"), Id(r, "workOrderId"), Id(r, "deviceId"), Id(r, "recipeVersionId"), Text(r, "defectCode"), Date(r, "from"), Date(r, "to"), ct, Text(r, "status") ?? Text(r, "result"))).RequireAuthorization("quality.read");
        foreach (var path in new[] { "production-summary", "quality", "device-states", "vision-ng", "oee" })
            api.MapGet("/analytics/" + path, (HttpRequest r, AnalyticsService s, CancellationToken ct) => s.SummaryAsync(Date(r, "from"), Date(r, "to"), Id(r, "lineId"), Id(r, "productId"), ct, Id(r, "factoryId"), Id(r, "workshopId"))).RequireAuthorization("analytics.read");
    }

    private static async Task<IResult> UploadImageAsync(HttpRequest request, VisionService service, CancellationToken ct)
    {
        Guard.Against(!request.HasFormContentType || request.ContentLength > BusinessPngValidator.MaximumBytes + 65536, "INVALID_IMAGE_UPLOAD", "请通过multipart上传最多12MiB的PNG。");
        var form = await request.ReadFormAsync(ct);
        var file = form.Files.GetFile("file");
        Guard.Against(file is null || form.Files.Count != 1 || file.Length is < 1 or > BusinessPngValidator.MaximumBytes, "INVALID_IMAGE_UPLOAD", "必须上传一个file字段PNG文件。");
        await using var stream = file!.OpenReadStream();
        using var memory = new MemoryStream(); var buffer = new byte[81920]; int count;
        while ((count = await stream.ReadAsync(buffer, ct)) > 0)
        {
            Guard.Against(memory.Length + count > BusinessPngValidator.MaximumBytes, "IMAGE_TOO_LARGE", "图像超过12MiB。");
            memory.Write(buffer, 0, count);
        }
        return Results.Ok(await service.UploadAsync(memory.ToArray(), Key(request), ct));
    }

    private static AuthorizationPolicy Any(params string[] permissions) => new AuthorizationPolicyBuilder().RequireAuthenticatedUser()
        .RequireAssertion(context => permissions.Any(p => context.User.HasClaim("permission", p))).Build();
    private static string? Key(HttpRequest request) => request.Headers["Idempotency-Key"].FirstOrDefault();
    private static string? Text(HttpRequest request, string name) => string.IsNullOrWhiteSpace(request.Query[name]) ? null : request.Query[name].ToString();
    private static Guid? Id(HttpRequest request, string name)
    {
        var value = Text(request, name); if (value is null) return null;
        Guard.Against(!Guid.TryParse(value, out var id), "INVALID_QUERY", $"{name}必须为GUID。"); return id;
    }
    private static DateTimeOffset? Date(HttpRequest request, string name)
    {
        var value = Text(request, name); if (value is null) return null;
        Guard.Against(!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ||
            !System.Text.RegularExpressions.Regex.IsMatch(value, @"(?:Z|[+-]\d{2}:\d{2})$"), "INVALID_QUERY", $"{name}必须为带时区ISO8601。"); return time;
    }
    private static ListQuery Query(HttpRequest request)
    {
        static int Parse(HttpRequest r, string key, int fallback)
        {
            if (!r.Query.ContainsKey(key)) return fallback;
            Guard.Against(!int.TryParse(r.Query[key], out var result), "INVALID_PAGING", "分页参数必须为整数。"); return result;
        }
        return new(Parse(request, "page", 1), Parse(request, "pageSize", 20), Text(request, "search"), Text(request, "sortBy"), Text(request, "sortDirection"));
    }
}
