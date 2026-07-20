using BethanysPieShop.Contracts.Services;
using BethanysPieShop.Model;

namespace BethanysPieShop.Services
{
    public class PieShopKnowledgeService : IPieShopKnowledgeService
    {
        private static readonly List<PolicyEntry> Policies =
        [
            new("pickup", "Orders should be picked up during the selected pickup window. Staff can hold a pie for up to 30 minutes after the pickup time."),
            new("refund", "Refunds are available for cancelled standard orders until 24 hours before pickup. Custom orders are reviewed by a manager."),
            new("allergy", "The shop can provide ingredient information, but staff must not guarantee that a product is safe for severe allergies because of shared equipment."),
            new("storage", "Fruit pies can be stored at room temperature for the day of pickup. Cream pies and cheesecakes should be refrigerated."),
            new("custom order", "Custom pie requests require at least 48 hours of notice and manager approval for unusual ingredients or decorations.")
        ];

        private readonly IPieDataService _pieDataService;

        public PieShopKnowledgeService(IPieDataService pieDataService)
        {
            _pieDataService = pieDataService;
        }

        public async Task<string> SearchProductsAsync(string query)
        {
            IEnumerable<Pie> pies = await _pieDataService.GetAllPies();
            string normalizedQuery = Normalize(query);

            List<Pie> matches = pies
                .Where(pie => ProductMatches(pie, normalizedQuery))
                .Take(5)
                .ToList();

            if (matches.Count == 0)
            {
                matches = pies.Take(5).ToList();
            }

            if (matches.Count == 0)
            {
                return "No products are currently available in the pie catalog.";
            }

            return string.Join(Environment.NewLine, matches.Select(FormatPie));
        }

        public Task<string> LookupPolicyAsync(string topic)
        {
            string normalizedTopic = Normalize(topic);

            List<PolicyEntry> matches = Policies
                .Where(policy => normalizedTopic.Contains(policy.Topic, StringComparison.OrdinalIgnoreCase)
                    || policy.Topic.Contains(normalizedTopic, StringComparison.OrdinalIgnoreCase)
                    || policy.Text.Contains(normalizedTopic, StringComparison.OrdinalIgnoreCase))
                .Take(3)
                .ToList();

            if (matches.Count == 0)
            {
                matches = Policies.Take(3).ToList();
            }

            return Task.FromResult(string.Join(Environment.NewLine, matches.Select(policy => $"{policy.Topic}: {policy.Text}")));
        }

        private static bool ProductMatches(Pie pie, string normalizedQuery)
        {
            return Normalize(pie.Name).Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase)
                || Normalize(pie.ShortDescription).Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase)
                || Normalize(pie.LongDescription).Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase);
        }

        private static string FormatPie(Pie pie)
        {
            return $"{pie.Name}: {pie.ShortDescription} Price: {pie.Price:C}. Details: {pie.LongDescription}";
        }

        private static string Normalize(string? value)
        {
            return string.Join(" ", (value ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        private sealed record PolicyEntry(string Topic, string Text);
    }
}
