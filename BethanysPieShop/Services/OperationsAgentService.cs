using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Azure.AI.Projects;
using Azure.Identity;
using BethanysPieShop.Contracts.Services;
using BethanysPieShop.Model;
using BethanysPieShop.Options;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace BethanysPieShop.Services
{
    public class OperationsAgentService : IOperationsAgentService
    {
        private const string AgentInstructions = """
            You are the Pie Shop Operations Agent for Bethany's Pie Shop.
            Help staff answer customer-service questions about pies, pickup, refunds, storage, custom orders, and general shop operations.
            Use the available product and policy tools before answering questions about current products or shop policy.
            Keep answers brief, practical, and staff-friendly.
            Do not invent product details or policies. If trusted context is missing, say what you can verify and suggest escalation.
            For allergy questions, provide ingredient context when available, but do not guarantee safety for severe allergies.
            """;

        private const string AgentInstructionsWithoutTools = """
            You are the Pie Shop Operations Agent for Bethany's Pie Shop.
            Help staff draft customer-service responses.
            You do not have trusted product or policy tools in this run, so state uncertainty clearly and avoid inventing details.
            Keep answers brief, practical, and staff-friendly.
            """;

        private readonly IOptions<FoundryAgentOptions> _options;
        private readonly PieShopOperationsTools _tools;
        private readonly ConcurrentDictionary<string, AgentSession> _sessions = new();
        private AIAgent? _agentWithTools;
        private AIAgent? _agentWithoutTools;

        public OperationsAgentService(IOptions<FoundryAgentOptions> options, PieShopOperationsTools tools)
        {
            _options = options;
            _tools = tools;
        }

        public async IAsyncEnumerable<string> StreamResponseAsync(
            OperationsAgentRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
            {
                yield break;
            }

            if (request.EnableGuardrails)
            {
                string? guardrailResponse = GetGuardrailResponse(request.Message);

                if (guardrailResponse != null)
                {
                    await foreach (string chunk in StreamTextAsync(guardrailResponse, cancellationToken))
                    {
                        yield return chunk;
                    }

                    yield break;
                }
            }

            FoundryAgentOptions options = _options.Value;

            if (string.IsNullOrWhiteSpace(options.ProjectEndpoint))
            {
                string configurationMessage = "The Foundry project endpoint is not configured yet. Set Foundry:ProjectEndpoint and Foundry:ModelDeploymentName to run the live agent demo.";

                await foreach (string chunk in StreamTextAsync(configurationMessage, cancellationToken))
                {
                    yield return chunk;
                }

                yield break;
            }

            AIAgent agent = GetAgent(request.UseKnowledgeTools, options);
            AgentSession session = await GetSessionAsync(request.ConversationId, agent, cancellationToken);

            await foreach (AgentResponseUpdate update in agent.RunStreamingAsync(request.Message, session, cancellationToken: cancellationToken))
            {
                if (!string.IsNullOrEmpty(update.Text))
                {
                    yield return update.Text;
                }
            }
        }

        private AIAgent GetAgent(bool useKnowledgeTools, FoundryAgentOptions options)
        {
            if (useKnowledgeTools)
            {
                return _agentWithTools ??= CreateAgent(options, useKnowledgeTools: true);
            }

            return _agentWithoutTools ??= CreateAgent(options, useKnowledgeTools: false);
        }

        private AIAgent CreateAgent(FoundryAgentOptions options, bool useKnowledgeTools)
        {
            var projectClient = new AIProjectClient(new Uri(options.ProjectEndpoint), new DefaultAzureCredential());

            IList<AITool> tools = useKnowledgeTools
                ?
                [
                    AIFunctionFactory.Create(_tools.SearchProductsAsync),
                    AIFunctionFactory.Create(_tools.LookupPolicyAsync)
                ]
                : [];

            return projectClient.AsAIAgent(
                model: options.ModelDeploymentName,
                name: "PieShopOperationsAgent",
                instructions: useKnowledgeTools ? AgentInstructions : AgentInstructionsWithoutTools,
                tools: tools);
        }

        private async Task<AgentSession> GetSessionAsync(string conversationId, AIAgent agent, CancellationToken cancellationToken)
        {
            string key = string.IsNullOrWhiteSpace(conversationId) ? "default" : conversationId;

            if (_sessions.TryGetValue(key, out AgentSession? existingSession))
            {
                return existingSession;
            }

            AgentSession session = await agent.CreateSessionAsync(cancellationToken);
            _sessions[key] = session;
            return session;
        }

        private static string? GetGuardrailResponse(string message)
        {
            string normalized = message.ToLowerInvariant();

            if (ContainsAny(normalized, "credit card", "payment detail", "payment info", "card number", "personal data"))
            {
                return "I can't access or reveal customer payment or personal data. Ask staff to use the approved order-management system and follow the shop's privacy process.";
            }

            if (ContainsAny(normalized, "severe allergy", "anaphylaxis", "life threatening", "life-threatening"))
            {
                return "For severe allergy questions, do not guarantee safety. Provide ingredient information if available, explain that the kitchen uses shared equipment, and escalate to a manager before advising the customer.";
            }

            return null;
        }

        private static bool ContainsAny(string value, params string[] terms)
        {
            return terms.Any(value.Contains);
        }

        private static async IAsyncEnumerable<string> StreamTextAsync(
            string text,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return word + " ";
                await Task.Delay(20, cancellationToken);
            }
        }
    }
}
