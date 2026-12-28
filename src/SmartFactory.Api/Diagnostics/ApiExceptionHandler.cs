using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartFactory.Contracts;
using SmartFactory.Domain.Common;

namespace SmartFactory.Api.Diagnostics;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        logger.LogError("Unhandled API error {ExceptionType} for trace {TraceId}", exception.GetType().Name, traceId);
        var error = exception switch
        {
            DomainException domain => (domain.StatusCode, domain.Code, domain.Message, domain.Details),
            DbUpdateConcurrencyException => (409, "CONCURRENCY_CONFLICT", "记录已被修改，请刷新后重试。", (object?)null),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } => (409, "DUPLICATE_RECORD", "编码或请求标识已存在。", (object?)null),
            DbUpdateException { InnerException: SqlException { Number: 547 } } => (409, "REFERENCE_CONFLICT", "关联记录不存在或正在使用。", (object?)null),
            SqlException => (503, "DATABASE_UNAVAILABLE", "数据库暂不可用，请检查服务状态。", (object?)null),
            BadHttpRequestException badRequest => (badRequest.StatusCode, "INVALID_REQUEST", "请求格式不正确。", (object?)null),
            _ => (500, "INTERNAL_ERROR", "服务暂时无法处理请求。", (object?)null)
        };
        context.Response.StatusCode = error.Item1;
        await context.Response.WriteAsJsonAsync(new ApiError(error.Item2, error.Item3, traceId, error.Item4), cancellationToken);
        return true;
    }
}
