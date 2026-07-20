namespace BethanysPieShop.Model
{
    public sealed record OperationsAgentRequest(
        string ConversationId,
        string Message,
        bool UseKnowledgeTools,
        bool EnableGuardrails);
}
