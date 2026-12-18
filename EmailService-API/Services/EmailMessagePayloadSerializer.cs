using System.Text.Json;
using EmailService_API.Models;

namespace EmailService_API.Services
{
    internal static class EmailMessagePayloadSerializer
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public static string Serialize(EnqueueIncomingMessage message)
        {
            ArgumentNullException.ThrowIfNull(message);

            return JsonSerializer.Serialize(new EnqueueIncomingMessage
            {
                UserName = message.UserName ?? "",
                Title = message.Title ?? "",
                CreatedEmail = message.CreatedEmail ?? "",
                CreatedName = message.CreatedName ?? "",
                IsSecure = message.IsSecure ?? false,
                BodyHtml = message.BodyHtml ?? "",
                MessageType = message.MessageType ?? "",
                IsImportantTag = message.IsImportantTag ?? false,
                CcEmail = message.CcEmail ?? "",
                BccEmail = message.BccEmail ?? "",
                IdempotencyKey = message.IdempotencyKey
            }, JsonOptions);
        }
    }
}
