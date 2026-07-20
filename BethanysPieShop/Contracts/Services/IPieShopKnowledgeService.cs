namespace BethanysPieShop.Contracts.Services
{
    public interface IPieShopKnowledgeService
    {
        Task<string> SearchProductsAsync(string query);
        Task<string> LookupPolicyAsync(string topic);
    }
}
