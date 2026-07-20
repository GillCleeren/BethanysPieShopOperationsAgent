using System.ComponentModel;
using BethanysPieShop.Contracts.Services;

namespace BethanysPieShop.Services
{
    public class PieShopOperationsTools
    {
        private readonly IPieShopKnowledgeService _knowledgeService;

        public PieShopOperationsTools(IPieShopKnowledgeService knowledgeService)
        {
            _knowledgeService = knowledgeService;
        }

        [Description("Search Bethany's Pie Shop product catalog for pies, descriptions, prices, and product details.")]
        public Task<string> SearchProductsAsync(
            [Description("The product, ingredient, or customer question to search for.")] string query)
        {
            return _knowledgeService.SearchProductsAsync(query);
        }

        [Description("Look up Bethany's Pie Shop operational policies, including pickup, refunds, storage, allergies, and custom orders.")]
        public Task<string> LookupPolicyAsync(
            [Description("The policy topic or customer-service question to search for.")] string topic)
        {
            return _knowledgeService.LookupPolicyAsync(topic);
        }
    }
}
