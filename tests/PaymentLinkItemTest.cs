using System.Net;
using System.Text;
using System.Text.Json;

using PayOS.Crypto;
using PayOS.Models.V2.PaymentRequests;

using Xunit;

namespace PayOS.Tests;

public class PaymentLinkItemTest
{
    private const string ChecksumKey = "k";

    private sealed class CapturingHandler(string responseBody) : HttpMessageHandler
    {
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
            };
        }
    }

    [Fact]
    public async Task CreateSendsItemCode()
    {
        var response = new CreatePaymentLinkResponse { PaymentLinkId = "x", OrderCode = 1 };
        var signature = new CryptoProvider().CreateSignatureFromObject(response, ChecksumKey);
        var handler = new CapturingHandler(
            JsonSerializer.Serialize(new { code = "00", desc = "success", data = response, signature }));
        var client = new PayOSClient(new PayOSOptions
        {
            ClientId = "c",
            ApiKey = "a",
            ChecksumKey = ChecksumKey,
            MaxRetries = 0,
            HttpClient = new HttpClient(handler)
        });

        await client.PaymentRequests.CreateAsync(new CreatePaymentLinkRequest
        {
            OrderCode = 1,
            Amount = 1000,
            Description = "test",
            CancelUrl = "http://localhost/cancel",
            ReturnUrl = "http://localhost/return",
            Items = [new PaymentLinkItem { Name = "a", Quantity = 1, Price = 1000, ItemCode = "SP-001" }]
        });

        using var sentBody = JsonDocument.Parse(handler.RequestBody!);
        Assert.Equal("SP-001", sentBody.RootElement.GetProperty("items")[0].GetProperty("itemCode").GetString());
    }
}