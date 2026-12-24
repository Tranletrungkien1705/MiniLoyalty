using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace MiniLoyalty.Services;

/// <summary>Trả 400 khi thân yêu cầu bắt buộc bị trống hoặc sai kiểu, 409 khi hai người cùng sửa một số dư. Trước đây cả hai là lỗi 500.</summary>
public sealed class RequestGuardFilter : IActionFilter, IExceptionFilter
{
    public void OnActionExecuting(ActionExecutingContext ctx)
    {
        foreach (var p in ctx.ActionDescriptor.Parameters.OfType<ControllerParameterDescriptor>())
        {
            if (p.BindingInfo?.BindingSource != BindingSource.Body) continue;
            if (ctx.ActionArguments.TryGetValue(p.Name, out var v) && v != null) continue;
            if (new NullabilityInfoContext().Create(p.ParameterInfo).WriteState != NullabilityState.NotNull) continue;
            ctx.Result = new BadRequestObjectResult(new { success = false, error = "Dữ liệu gửi lên trống hoặc sai kiểu.", message = "Dữ liệu gửi lên trống hoặc sai kiểu." });
            return;
        }
    }

    public void OnActionExecuted(ActionExecutedContext ctx) { }

    public void OnException(ExceptionContext ctx)
    {
        if (ctx.Exception is not DbUpdateConcurrencyException) return;
        const string msg = "Số liệu vừa được người khác cập nhật. Tải lại rồi thử lại.";
        ctx.Result = new ConflictObjectResult(new { success = false, error = msg, message = msg });
        ctx.ExceptionHandled = true;
    }
}
