using EmailService_API.Models;

namespace EmailService_API.Services
{
    public interface ISolaceMessagePublisher
    {
        void Publish(EnqueueIncomingMessage message);
    }
}
