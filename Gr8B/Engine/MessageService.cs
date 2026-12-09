using Gr8B.Models;

namespace Gr8B.Engine
{
    public class MessageService : IMessageService
    {
        private readonly AppDbContext _context;

        // Konstruktor wstrzykujący zależność DbContext
        public MessageService(AppDbContext context)
        {
            _context = context;
        }

        public IEnumerable<Message> GetMessages(string userId)
        {
            throw new NotImplementedException();
        }

        // Implementacja metody z interfejsu
        public int GetUnreadMessagesCount(string userId)
        {
            return 13;
                
                /*_context.Messages
                .Where(m => m.UserId == userId && !m.IsRead)
                .Count();*/
        }

        // Możesz dodać inne metody, np. pobieranie wiadomości
    }
}
