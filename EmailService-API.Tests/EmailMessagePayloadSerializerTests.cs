using System.Text.Json;
using EmailService_API.Models;
using EmailService_API.Services;
using Xunit;

namespace EmailService_API.Tests;

public class EmailMessagePayloadSerializerTests
{
    [Fact]
    public void Serialize_MapsStoredProcedureInputsAndIdempotencyKey()
    {
        var message = new EnqueueIncomingMessage
        {
            UserName = "mail-user",
            Title = "Hello",
            CreatedEmail = "sender@example.com",
            CreatedName = "Sender",
            IsSecure = true,
            BodyHtml = "<p>Hello</p>",
            MessageType = "html",
            IsImportantTag = true,
            CcEmail = "cc@example.com",
            BccEmail = "bcc@example.com",
            IdempotencyKey = "request-123"
        };

        using var payload = JsonDocument.Parse(EmailMessagePayloadSerializer.Serialize(message));
        var json = payload.RootElement;

        Assert.Equal("mail-user", json.GetProperty("userName").GetString());
        Assert.Equal("Hello", json.GetProperty("title").GetString());
        Assert.Equal("sender@example.com", json.GetProperty("createdEmail").GetString());
        Assert.Equal("Sender", json.GetProperty("createdName").GetString());
        Assert.True(json.GetProperty("isSecure").GetBoolean());
        Assert.Equal("<p>Hello</p>", json.GetProperty("bodyHtml").GetString());
        Assert.Equal("html", json.GetProperty("messageType").GetString());
        Assert.True(json.GetProperty("isImportantTag").GetBoolean());
        Assert.Equal("cc@example.com", json.GetProperty("ccEmail").GetString());
        Assert.Equal("bcc@example.com", json.GetProperty("bccEmail").GetString());
        Assert.Equal("request-123", json.GetProperty("idempotencyKey").GetString());
    }

    [Fact]
    public void Serialize_UsesStoredProcedureDefaultsAndAllowsMissingIdempotencyKey()
    {
        var message = new EnqueueIncomingMessage();

        using var payload = JsonDocument.Parse(EmailMessagePayloadSerializer.Serialize(message));
        var json = payload.RootElement;

        Assert.Equal("", json.GetProperty("userName").GetString());
        Assert.Equal("", json.GetProperty("title").GetString());
        Assert.Equal("", json.GetProperty("createdEmail").GetString());
        Assert.Equal("", json.GetProperty("createdName").GetString());
        Assert.False(json.GetProperty("isSecure").GetBoolean());
        Assert.Equal("", json.GetProperty("bodyHtml").GetString());
        Assert.Equal("", json.GetProperty("messageType").GetString());
        Assert.False(json.GetProperty("isImportantTag").GetBoolean());
        Assert.Equal("", json.GetProperty("ccEmail").GetString());
        Assert.Equal("", json.GetProperty("bccEmail").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("idempotencyKey").ValueKind);
    }
}
