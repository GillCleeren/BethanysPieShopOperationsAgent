using BethanysPieShop.Contracts.Repositories;
using BethanysPieShop.Contracts.Services;
using BethanysPieShop.Model;

namespace BethanysPieShop.Services
{
    public class TicketDataService : ITicketDataService
    {
        private readonly ITicketRepository _ticketRepository;

        public TicketDataService(ITicketRepository ticketRepository)
        {
            _ticketRepository = ticketRepository;
        }

        public async Task<Ticket> AddMessageToTicket(int ticketId, TicketMessage ticketMessage)
        {
            Ticket ticket = await _ticketRepository.GetTicketById(ticketId) ?? throw new Exception("Ticket not found");

            if (ticketMessage.CreatedDate == default)
            {
                ticketMessage.CreatedDate = DateTime.Now;
            }

            ticket.TicketMessages.Add(ticketMessage);
            ticket.LastModifiedDate = DateTime.Now;

            UpdateTicketSnapshot(ticket);

            return await _ticketRepository.UpdateTicket(ticket);
        }

        public async Task<Ticket> AddTicket(Ticket ticket)
        {
            ticket.CreatedDate = DateTime.Now;
            ticket.LastModifiedDate = DateTime.Now;
            ticket.TicketMessages ??= [];

            foreach (TicketMessage message in ticket.TicketMessages.Where(message => message.CreatedDate == default))
            {
                message.CreatedDate = ticket.CreatedDate;
            }

            UpdateTicketSnapshot(ticket);

            return await _ticketRepository.AddTicket(ticket);
        }

        public async Task DeleteTicket(int ticketId)
        {
            await _ticketRepository.DeleteTicket(ticketId);
        }

        public async Task<IEnumerable<Ticket>> GetAllTickets()
        {
            return await _ticketRepository.GetAllTickets();
        }

        public async Task<Ticket> GetTicketDetails(int ticketId)
        {
            return await _ticketRepository.GetTicketById(ticketId);
        }

        public async Task UpdateTicket(Ticket ticket)
        {
            UpdateTicketSnapshot(ticket);
            await _ticketRepository.UpdateTicket(ticket);
        }

        public async Task<IEnumerable<Ticket>> GetTicketByCustomerId(string customerId)
        {
            return await _ticketRepository.GetTicketByCustomerId(customerId);
        }

        public async Task<IEnumerable<Ticket>> GetTicketsByStatus(TicketStatus ticketStatus)
        {
            return await _ticketRepository.GetTicketsByStatus(ticketStatus);
        }

        private static void UpdateTicketSnapshot(Ticket ticket)
        {
            string latestCustomerMessage = ticket.TicketMessages?
                .LastOrDefault(message => !message.IsSupportMessage && !string.IsNullOrWhiteSpace(message.Message))
                ?.Message ?? string.Empty;

            string latestMessage = ticket.TicketMessages?
                .LastOrDefault(message => !string.IsNullOrWhiteSpace(message.Message))
                ?.Message ?? "Support request";

            string titleSource = string.IsNullOrWhiteSpace(latestCustomerMessage) ? latestMessage : latestCustomerMessage;

            ticket.Title = CreateTitle(titleSource);
            ticket.Summary = CreateSummary(ticket);
            ticket.CustomerSentimentScore = null;
        }

        private static string CreateTitle(string message)
        {
            string normalized = Normalize(message);

            if (normalized.Length <= 60)
            {
                return normalized;
            }

            return normalized[..57] + "...";
        }

        private static string CreateSummary(Ticket ticket)
        {
            IEnumerable<TicketMessage> messages = ticket.TicketMessages ?? [];

            TicketMessage? latestMessage = messages
                .LastOrDefault(message => !string.IsNullOrWhiteSpace(message.Message));

            if (latestMessage == null)
            {
                return "No messages yet.";
            }

            string role = latestMessage.IsSupportMessage ? "Support" : "Customer";
            return $"{role}: {CreateTitle(latestMessage.Message)}";
        }

        private static string Normalize(string value)
        {
            string normalized = string.Join(" ", value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            return string.IsNullOrWhiteSpace(normalized) ? "Support request" : normalized;
        }
    }
}
