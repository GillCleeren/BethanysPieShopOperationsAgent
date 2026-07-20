using BethanysPieShop.Model;

namespace BethanysPieShop.Contracts.Services
{
    public interface IOperationsAgentService
    {
        IAsyncEnumerable<string> StreamResponseAsync(OperationsAgentRequest request, CancellationToken cancellationToken = default);
    }
}
