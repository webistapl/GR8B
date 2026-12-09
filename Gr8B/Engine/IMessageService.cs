using Gr8B.Models;

namespace Gr8B.Engine
{
    public interface IMessageService
    {
        // Metoda zwracająca liczbę nieprzeczytanych wiadomości dla danego użytkownika
        int GetUnreadMessagesCount(string userId);

        // Możesz dodać inne metody, np. do pobierania wiadomości
        IEnumerable<Message> GetMessages(string userId);
    }
}
