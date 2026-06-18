using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.Text.Json;

namespace WpfApp1.Agents
{
    /// <summary>
    /// 意图判断 Agent，用于判断用户意图并决定是否调用 UIAgent
    /// </summary>
    public class IntentAgent
    {
        private readonly ChatCompletionAgent _agent;
        private readonly ChatHistory _chatHistory = [];
        private readonly UIAgent _uiAgent;
        private readonly ILogger _logger;

        private const string DefaultInstructions = """
            你是一个意图判断助手。你的职责是分析用户的消息，判断用户的意图。

            你需要判断用户是否想要添加或管理界面控件：
            - 如果用户想要添加控件（如按钮、文本、列表、串口读取控件等）
            - 如果用户想要查看当前界面上的控件
            - 如果用户想要撤回/重做控件操作

            以上情况，请回复 "ADD_CONTROL"。

            如果用户只是在闲聊、问问题、或者其他与控件管理无关的请求，请直接回复用户的问题，不要回复 "ADD_CONTROL"。

            重要：
            - 只有明确涉及控件操作的请求才回复 "ADD_CONTROL"
            - 如果不确定，默认直接回复用户的问题
            - 请使用纯文本回复，不要使用markdown格式
            """;

        /// <summary>
        /// 创建 IntentAgent 实例
        /// </summary>
        /// <param name="kernel">已注册插件的 Kernel</param>
        /// <param name="uiAgent">UI Agent 实例</param>
        /// <param name="logger">日志记录器</param>
        public IntentAgent(Kernel kernel, UIAgent uiAgent, ILogger logger)
        {
            _uiAgent = uiAgent;
            _logger = logger;

            _agent = new ChatCompletionAgent
            {
                Kernel = kernel,
                Name = "IntentAgent",
                Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
                {
                    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
                })
            };

            _chatHistory.AddSystemMessage(DefaultInstructions);
            _logger.LogInformation("[IntentAgent] 系统提示词已加载");
        }

        /// <summary>
        /// 处理用户输入，判断意图并返回回复
        /// </summary>
        public async Task<string> InvokeAsync(string userInput)
        {
            _logger.LogInformation("[IntentAgent] 用户输入: {Input}", userInput);

            _chatHistory.AddUserMessage(userInput);

            // 记录发送给 AI 的完整聊天历史
            LogChatHistory("IntentAgent");

            string intentResponse = "";
            await foreach (var msg in _agent.InvokeAsync(_chatHistory))
            {
                if (!string.IsNullOrEmpty(msg.Message.Content))
                {
                    intentResponse += msg.Message.Content;
                }
            }

            _chatHistory.AddAssistantMessage(intentResponse);
            _logger.LogInformation("[IntentAgent] AI 原始回复: {Response}", intentResponse);

            if (intentResponse.Trim().ToUpper() == "ADD_CONTROL")
            {
                _logger.LogInformation("[IntentAgent] 意图: ADD_CONTROL → 转交 UIAgent");
                return await _uiAgent.InvokeAsync(userInput);
            }

            _logger.LogInformation("[IntentAgent] 意图: 直接回复");
            return intentResponse;
        }

        /// <summary>
        /// 记录完整的聊天历史（含系统提示词）
        /// </summary>
        private void LogChatHistory(string agentName)
        {
            _logger.LogInformation("[{Agent}] ===== 发送给 AI 的完整消息历史 =====", agentName);
            for (int i = 0; i < _chatHistory.Count; i++)
            {
                var msg = _chatHistory[i];
                var role = msg.Role.Label;
                var content = msg.Content ?? "(null)";
                _logger.LogInformation("[{Agent}] [{Index}] Role={Role}, Content={Content}", agentName, i, role, content);
            }
            _logger.LogInformation("[{Agent}] ===== 消息历史结束 (共 {Count} 条) =====", agentName, _chatHistory.Count);
        }

        /// <summary>
        /// 清空对话历史（保留系统提示词）
        /// </summary>
        public void ClearHistory()
        {
            _chatHistory.Clear();
            _chatHistory.AddSystemMessage(DefaultInstructions);
            _uiAgent.ClearHistory();
        }
    }
}
