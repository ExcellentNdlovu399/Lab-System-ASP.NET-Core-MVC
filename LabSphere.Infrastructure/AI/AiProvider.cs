using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LabSphere.Application.AI;
using Microsoft.Extensions.Configuration;

namespace LabSphere.Infrastructure.AI;

public sealed class AiProvider(IHttpClientFactory clients, IConfiguration config) : IAiProvider
{
    public IReadOnlyList<AiProviderOption> Options()
    {
        bool external = config.GetValue<bool>("AI:AllowExternal");
        var options = new List<AiProviderOption>();
        foreach (var type in new[]{"ollama","gemini","openai"})
        {
            var section = config.GetSection("AI:"+type);
            var model = section["Model"] ?? (type=="ollama"?"llama3.2:3b":"");
            options.Add(Build(type,type,model,section.GetValue("Enabled",true),section.GetValue<bool>("Vision"),external));
        }
        // Server-owned allowlist. Users submit an alias, never a URL or arbitrary model ID.
        foreach(var section in config.GetSection("AI:AdditionalModels").GetChildren().Take(12))
        {
            var key=section.Key;
            var type=section["Provider"]?.ToLowerInvariant();
            if(type is not ("ollama" or "gemini" or "openai") || key.Length is <1 or >60 ||
               !key.All(c=>char.IsAsciiLetterOrDigit(c)||c is '-' or '_') || options.Any(x=>x.Key.Equals(key,StringComparison.OrdinalIgnoreCase)))continue;
            options.Add(Build(key,type,section["Model"]??"",section.GetValue("Enabled",false),section.GetValue<bool>("Vision"),external));
        }
        return options;
    }
    private AiProviderOption Build(string key,string type,string model,bool enabled,bool vision,bool external)
    {
        bool isExternal=type!="ollama";
        bool credentials=!isExternal||!string.IsNullOrWhiteSpace(config[$"AI:{type}:ApiKey"]);
        bool localTag=isExternal||(!model.Contains("cloud",StringComparison.OrdinalIgnoreCase)&&!model.Contains("://",StringComparison.Ordinal));
        return new(key,type switch{"ollama"=>"Ollama · local","gemini"=>"Google Gemini",_=>"OpenAI"},model,
            enabled&&!string.IsNullOrWhiteSpace(model)&&credentials&&localTag&&(!isExternal||external),isExternal,vision,type);
    }

    public async Task<string> GenerateAsync(string provider,string instructions,IReadOnlyList<AiMessage> messages,CancellationToken ct,Func<string,CancellationToken,Task>? onDelta=null)
    {
        var option=Options().SingleOrDefault(x=>x.Key==provider&&x.Enabled)??throw new AiUnavailableException("This model is disabled or not configured.");
        if(messages.Any(m=>m.ImageBase64!=null)&&!option.Vision)throw new AiUnavailableException("The selected model is not approved for images.");
        var type=option.ProviderType;
        bool stream=onDelta is not null;
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        var token=timeout.Token;
        var client=clients.CreateClient("LabSphereAI");
        using var request=BuildRequest(option,instructions,messages,stream);
        using var response=await client.SendAsync(request,stream?HttpCompletionOption.ResponseHeadersRead:HttpCompletionOption.ResponseContentRead,token);
        if(!response.IsSuccessStatusCode)throw new AiUnavailableException($"Model returned HTTP {(int)response.StatusCode}. Check the configured model, local service, credentials or quota.");
        if(stream)
        {
            using var body=await response.Content.ReadAsStreamAsync(token);
            using var reader=new StreamReader(body);
            return await ReadStreamAsync(type,reader,onDelta!,token);
        }
        using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        var answer=ReadText(type,json.RootElement);
        if(string.IsNullOrWhiteSpace(answer))throw new AiUnavailableException("The model did not return an answer. Try another approved model or a more specific question.");
        return answer.Length>20000?answer[..20000]+"\n[Response shortened]":answer;
    }

    private HttpRequestMessage BuildRequest(AiProviderOption option,string instructions,IReadOnlyList<AiMessage> messages,bool stream)
    {
        switch(option.ProviderType)
        {
            case "ollama":
                return new(HttpMethod.Post,"http://127.0.0.1:11434/api/chat"){Content=JsonContent.Create(new {
                    model=option.Model,stream,messages=new[]{new AiMessage("system",instructions)}.Concat(messages).Select(m=>m.ImageBase64 is null?(object)new{role=m.Role,content=m.Content}:new{role=m.Role,content=m.Content,images=new[]{m.ImageBase64}}),
                    options=new{num_predict=2048,num_ctx=8192,temperature=0.2}})};
            case "gemini":
                var gemini=new HttpRequestMessage(HttpMethod.Post,"https://generativelanguage.googleapis.com/v1beta/models/"+Uri.EscapeDataString(option.Model)+(stream?":streamGenerateContent?alt=sse":":generateContent")){Content=JsonContent.Create(new {
                    systemInstruction=new{parts=new[]{new{text=instructions}}},
                    contents=messages.Select(m=>new{role=m.Role=="assistant"?"model":"user",parts=m.ImageBase64 is null?new object[]{new{text=m.Content}}:new object[]{new{text=m.Content},new{inline_data=new{mime_type=m.ImageMime,data=m.ImageBase64}}}}),
                    generationConfig=new{maxOutputTokens=2400,temperature=0.2}})};
                gemini.Headers.Add("x-goog-api-key",config["AI:Gemini:ApiKey"]!);return gemini;
            default:
                var openai=new HttpRequestMessage(HttpMethod.Post,"https://api.openai.com/v1/responses"){Content=JsonContent.Create(new {
                    model=option.Model,instructions,stream,input=messages.Select(m=>new{role=m.Role,content=m.ImageBase64 is null?(object)m.Content:new object[]{new{type="input_text",text=m.Content},new{type="input_image",image_url="data:"+m.ImageMime+";base64,"+m.ImageBase64}}}),max_output_tokens=3000,store=false})};
                openai.Headers.Authorization=new AuthenticationHeaderValue("Bearer",config["AI:OpenAI:ApiKey"]!);return openai;
        }
    }

    private static string? ReadText(string type,JsonElement root)=>type switch
    {
        "ollama"=>root.TryGetProperty("message",out var msg)&&msg.TryGetProperty("content",out var c)?c.GetString():null,
        "gemini"=>root.TryGetProperty("candidates",out var cs)?string.Join("",cs.EnumerateArray().Take(1).SelectMany(c=>c.TryGetProperty("content",out var co)&&co.TryGetProperty("parts",out var ps)?ps.EnumerateArray().ToArray():[]).Where(p=>p.TryGetProperty("text",out _)&&!(p.TryGetProperty("thought",out var t)&&t.ValueKind==JsonValueKind.True)).Select(p=>p.GetProperty("text").GetString())):null,
        _=>root.TryGetProperty("output",out var os)?string.Join("\n",os.EnumerateArray().Where(o=>o.TryGetProperty("type",out var ty)&&ty.GetString()=="message").SelectMany(o=>o.TryGetProperty("content",out var co)?co.EnumerateArray().ToArray():[]).Where(p=>p.TryGetProperty("type",out var ty)&&ty.GetString()=="output_text").Select(p=>p.GetProperty("text").GetString())):null
    };

    public static async Task<string> ReadStreamAsync(string type,TextReader reader,Func<string,CancellationToken,Task> onDelta,CancellationToken ct)
    {
        var answer=new StringBuilder();bool completed=false,shortened=false;
        while(await reader.ReadLineAsync(ct) is { } line)
        {
            if(line.Length>256000)throw new AiUnavailableException("The model returned an oversized streaming event.");
            if(type!="ollama") {if(!line.StartsWith("data:",StringComparison.Ordinal))continue;line=line[5..].TrimStart();}
            if(string.IsNullOrWhiteSpace(line)||line=="[DONE]")continue;
            using var json=JsonDocument.Parse(line);var root=json.RootElement;
            if(root.TryGetProperty("error",out _))throw new AiUnavailableException("The provider interrupted generation.");
            string? delta=null;
            if(type=="openai")
            {
                var kind=root.TryGetProperty("type",out var k)?k.GetString():null;
                if(kind is "error" or "response.failed" or "response.incomplete")throw new AiUnavailableException("The provider did not complete this response.");
                if(kind=="response.output_text.delta")delta=root.GetProperty("delta").GetString();
                if(kind=="response.completed")completed=true;
            }
            else
            {
                delta=ReadText(type,root);
                if(type=="ollama"&&root.TryGetProperty("done",out var d)&&d.ValueKind==JsonValueKind.True)
                {completed=true;shortened=root.TryGetProperty("done_reason",out var r)&&r.GetString()=="length";}
                if(type=="gemini"&&root.TryGetProperty("candidates",out var list)&&list.GetArrayLength()>0&&list[0].TryGetProperty("finishReason",out var reason))
                {
                    var finish=reason.GetString();
                    if(finish is "STOP" or "MAX_TOKENS"){completed=true;shortened=finish=="MAX_TOKENS";}
                    else if(!string.IsNullOrEmpty(finish)&&finish!="FINISH_REASON_UNSPECIFIED")throw new AiUnavailableException("The model stopped before completing the response.");
                }
            }
            if(!string.IsNullOrEmpty(delta))
            {
                if(answer.Length+delta.Length>20000)throw new AiUnavailableException("The generated response exceeded its display limit. Ask a more focused question.");
                answer.Append(delta);await onDelta(delta,ct);
            }
            if(completed)break;
        }
        if(!completed)throw new AiUnavailableException("The model connection ended before completion. The partial response was not saved.");
        if(string.IsNullOrWhiteSpace(answer.ToString()))throw new AiUnavailableException("The model returned no visible answer. Try another approved model.");
        if(shortened){const string warning="\n\n[Model output limit reached; ask a follow-up for more.]";answer.Append(warning);await onDelta(warning,ct);}
        return answer.ToString();
    }
}
public sealed class AiUnavailableException(string message):Exception(message) { }
