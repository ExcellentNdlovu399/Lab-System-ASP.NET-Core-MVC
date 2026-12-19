using System.Net;
using LabSphere.Application.AI;
using LabSphere.Infrastructure.AI;
using Microsoft.Extensions.Configuration;
using Xunit;
namespace LabSphere.IntegrationTests;
public sealed class AiProviderTests
{
    [Theory]
    [InlineData("ollama", "http://127.0.0.1:11434/api/chat", "{\"message\":{\"content\":\"Example answer\"}}")]
    [InlineData("gemini", "https://generativelanguage.googleapis.com/v1beta/models/test-model:generateContent", "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"Example answer\"}]}}]}")]
    [InlineData("openai", "https://api.openai.com/v1/responses", "{\"output\":[{\"type\":\"message\",\"content\":[{\"type\":\"output_text\",\"text\":\"Example answer\"}]}]}")]
    public async Task FixedEndpointParsesText(string key,string url,string json)
    {
        var cfg=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"AI:AllowExternal","true"},{"AI:Gemini:Model","test-model"},{"AI:Gemini:ApiKey","fake-test-key"},{"AI:OpenAI:Model","test-model"},{"AI:OpenAI:ApiKey","fake-test-key"}}).Build();
        using var client=new HttpClient(new Stub(url,json));
        var provider=new AiProvider(new Factory(client),cfg);
        Assert.Equal("Example answer",await provider.GenerateAsync(key,"test",new[]{new AiMessage("user","question")},default));
    }
    [Fact]
    public async Task ExternalProvidersDisabledByDefault()
    {
        var cfg=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"AI:OpenAI:Model","test-model"},{"AI:OpenAI:ApiKey","fake-test-key"}}).Build();
        using var client=new HttpClient(new Stub("never", "{}"));
        var provider=new AiProvider(new Factory(client),cfg);
        Assert.False(provider.Options().Single(x=>x.Key=="openai").Enabled);
        await Assert.ThrowsAsync<AiUnavailableException>(()=>provider.GenerateAsync("openai","test",new[]{new AiMessage("user","question")},default));
    }
    private sealed class Factory(HttpClient client):IHttpClientFactory{public HttpClient CreateClient(string name)=>client;}
    private sealed class Stub(string url,string json):HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellationToken)
        {
            Assert.Equal(url,request.RequestUri!.AbsoluteUri);Assert.Equal(HttpMethod.Post,request.Method);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json)});
        }
    }
}
