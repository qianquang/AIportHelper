using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace WpfApp1.Logging
{
    /// <summary>
    /// SK 函数调用过滤器，自动拦截所有 [KernelFunction] 工具的调用和返回，记录日志
    /// </summary>
    public class AgentLoggingFilter : IFunctionInvocationFilter
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private readonly ILogger _logger;

        public AgentLoggingFilter(ILogger logger)
        {
            _logger = logger;
        }

        public async Task OnFunctionInvocationAsync(
            FunctionInvocationContext context,
            Func<FunctionInvocationContext, Task> next)
        {
            var argsJson = context.Arguments.Count > 0
                ? JsonSerializer.Serialize(context.Arguments.ToDictionary(kv => kv.Key, kv => kv.Value?.ToString()), JsonOptions)
                : "(无参数)";

            _logger.LogInformation("[工具调用] {Function}({Args})", context.Function.Name, argsJson);

            await next(context);

            var result = context.Result?.ToString() ?? "(null)";
            if (result.Length > 500)
                result = result[..500] + "...(已截断)";

            _logger.LogInformation("[工具返回] {Function} → {Result}", context.Function.Name, result);
        }
    }
}
