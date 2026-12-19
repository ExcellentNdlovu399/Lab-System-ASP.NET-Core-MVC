using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LabSphere.Application.AI;
using LabSphere.Application.Operations;
using LabSphere.Infrastructure.AI;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace LabSphere.IntegrationTests;

public sealed class AiResearch42Tests
{
    [Theory]
    [InlineData("ollama","{\"message\":{\"content\":\"Hello \"},\"done\":false}\n{\"message\":{\"content\":\"researcher\"},\"done\":true}")]
    [InlineData("gemini","data: {\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"Hello \"}]}}]}\n\ndata: {\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"researcher\"}]},\"finishReason\":\"STOP\"}]}")]
    [InlineData("openai","data: {\"type\":\"response.output_text.delta\",\"delta\":\"Hello \"}\n\ndata: {\"type\":\"response.output_text.delta\",\"delta\":\"researcher\"}\n\ndata: {\"type\":\"response.completed\"}")]
    public async Task StreamingCombinesDeltasOnlyAfterCompletion(string type,string payload)
    {
        var shown=new StringBuilder();
        var answer=await AiProvider.ReadStreamAsync(type,new StringReader(payload),(text,ct)=>{shown.Append(text);return Task.CompletedTask;},default);
        Assert.Equal("Hello researcher",answer);Assert.Equal(answer,shown.ToString());
    }
    [Fact]
    public async Task InterruptedStreamIsRejected()
    {
        await Assert.ThrowsAsync<AiUnavailableException>(()=>AiProvider.ReadStreamAsync("ollama",new StringReader("{\"message\":{\"content\":\"partial\"},\"done\":false}"),(_,_)=>Task.CompletedTask,default));
    }
    [Fact]
    public async Task EmptyStreamIsRejected()
    {
        await Assert.ThrowsAsync<AiUnavailableException>(()=>AiProvider.ReadStreamAsync("ollama",new StringReader("{\"message\":{\"content\":\"\"},\"done\":true}"),(_,_)=>Task.CompletedTask,default));
    }
    [Fact]
    public void LongTextChunkingPreservesAllCharacters()
    {
        var text=string.Concat(Enumerable.Range(0,2600).Select(i=>$"row {i} 🔬\n"));
        var pieces=EvidenceAnalysis.Chunk(text).ToArray();
        Assert.True(pieces.Length>1);Assert.All(pieces,x=>Assert.InRange(x.Length,1,EvidenceAnalysis.ChunkSize));
        Assert.Equal(text,string.Concat(pieces));
    }
    [Fact]
    public async Task MultiFileAnalysisProcessesEverySection()
    {
        var provider=new RecordingProvider();var analysis=new EvidenceAnalysis(provider);
        var docs=new[]{new EvidenceDocument("a.txt",new("File A"),[new("A","first "+new string('a',11000)+" lastA")]),
            new EvidenceDocument("b.txt",new("File B"),[new("B","lastB")])};
        var result=await analysis.PrepareAsync("test","read only","review",docs,1,default,null);
        Assert.Contains(provider.Inputs,x=>x.Contains("lastA"));
        Assert.Contains(provider.Inputs,x=>x.Contains("lastB"));
        Assert.Contains("[S2]",result.Context);
    }
    [Fact]
    public void CombinedEvidenceLimitIsEnforced()
    {
        var docs=Enumerable.Range(1,5).Select(i=>new EvidenceDocument(i+".txt",new("File"),[new("Text","a")])).ToArray();
        Assert.Throws<AiUnavailableException>(()=>EvidenceAnalysis.Validate(docs));
    }
    [Fact]
    public void ScopedEncryptionRejectsOtherUserTenantAndThread()
    {
        var p=new EphemeralDataProtectionProvider();var org=Guid.NewGuid();var thread=Guid.NewGuid();
        var ciphertext=EvidenceProtection.ForThread(p,org,"a",thread).Protect("private evidence");
        Assert.DoesNotContain("private evidence",ciphertext);
        Assert.Equal("private evidence",EvidenceProtection.ForThread(p,org,"a",thread).Unprotect(ciphertext));
        Assert.Throws<CryptographicException>(()=>EvidenceProtection.ForThread(p,org,"b",thread).Unprotect(ciphertext));
        Assert.Throws<CryptographicException>(()=>EvidenceProtection.ForThread(p,Guid.NewGuid(),"a",thread).Unprotect(ciphertext));
        Assert.Throws<CryptographicException>(()=>EvidenceProtection.ForThread(p,org,"a",Guid.NewGuid()).Unprotect(ciphertext));
    }
    [Fact]
    public void OldConversationJsonStillDeserializes()
    {
        var json="""[{"Question":"old","Answer":"answer","Provider":"Ollama","Model":"text","Scope":"general","CreatedAt":"2026-12-01T00:00:00Z","Sources":[]}]""";
        var turn=Assert.Single(JsonSerializer.Deserialize<List<AiTurn>>(json)!);
        Assert.Null(turn.ProtectedEvidence);Assert.Null(turn.RetainedNames);Assert.Equal("answer",turn.Answer);
    }
    [Fact]
    public void DocxParagraphsAndTablesExtractInOrder()
    {
        var doc=Zip(new Dictionary<string,string>{
            ["word/document.xml"]="""
            <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>
            <w:p><w:r><w:t>Purpose</w:t></w:r></w:p>
            <w:tbl><w:tr><w:tc><w:p><w:r><w:t>Sample</w:t></w:r></w:p></w:tc><w:tc><w:p><w:r><w:t>42</w:t></w:r></w:p></w:tc></w:tr></w:tbl>
            <w:p><w:r><w:t>Conclusion</w:t></w:r></w:p></w:body></w:document>
            """});
        var section=Assert.Single(OfficeText.ExtractSections(doc,".docx",default));
        Assert.Contains("| Sample | 42 |",section.Text);
        Assert.True(section.Text.IndexOf("Purpose",StringComparison.Ordinal)<section.Text.IndexOf("Conclusion",StringComparison.Ordinal));
    }
    [Fact]
    public void SlidesUseManifestOrder()
    {
        var doc=Zip(new Dictionary<string,string>{
            ["ppt/presentation.xml"]="""<p:presentation xmlns:p="http://schemas.openxmlformats.org/presentationml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><p:sldIdLst><p:sldId r:id="r2"/><p:sldId r:id="r1"/></p:sldIdLst></p:presentation>""",
            ["ppt/_rels/presentation.xml.rels"]="""<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="r1" Target="slides/slide1.xml"/><Relationship Id="r2" Target="slides/slide2.xml"/></Relationships>""",
            ["ppt/slides/slide1.xml"]="""<root xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main"><a:p><a:r><a:t>Second</a:t></a:r></a:p></root>""",
            ["ppt/slides/slide2.xml"]="""<root xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main"><a:p><a:r><a:t>First</a:t></a:r></a:p></root>"""});
        var sections=OfficeText.ExtractSections(doc,".pptx",default);
        Assert.Equal("First",sections[0].Text);Assert.Equal("Second",sections[1].Text);
    }
    [Fact]
    public void ModelAllowlistDisablesRemoteAndCloudTagByDefault()
    {
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{
            ["AI:AdditionalModels:vision:Provider"]="ollama",["AI:AdditionalModels:vision:Model"]="qwen2.5vl:3b",["AI:AdditionalModels:vision:Vision"]="true",["AI:AdditionalModels:vision:Enabled"]="true",
            ["AI:AdditionalModels:cloud:Provider"]="ollama",["AI:AdditionalModels:cloud:Model"]="remote-cloud",["AI:AdditionalModels:cloud:Enabled"]="true",
            ["AI:AdditionalModels:remote:Provider"]="gemini",["AI:AdditionalModels:remote:Model"]="test",["AI:AdditionalModels:remote:Enabled"]="true",["AI:Gemini:ApiKey"]="test"}).Build();
        var models=new AiProvider(null!,config).Options();
        Assert.Contains(models,x=>x.Key=="vision"&&x.Enabled&&x.Vision);
        Assert.Contains(models,x=>x.Key=="cloud"&&!x.Enabled);
        Assert.Contains(models,x=>x.Key=="remote"&&!x.Enabled);
    }
    private static byte[] Zip(Dictionary<string,string> entries)
    {
        using var ms=new MemoryStream();
        using(var zip=new ZipArchive(ms,ZipArchiveMode.Create,true))
            foreach(var (name,content) in entries){using var writer=new StreamWriter(zip.CreateEntry(name).Open());writer.Write(content);}
        return ms.ToArray();
    }
    private sealed class RecordingProvider:IAiProvider
    {
        public List<string> Inputs{get;}=[];
        public IReadOnlyList<AiProviderOption> Options()=>[];
        public Task<string> GenerateAsync(string provider,string instructions,IReadOnlyList<AiMessage> messages,CancellationToken ct,Func<string,CancellationToken,Task>? onDelta=null)
        {Inputs.Add(messages.Last().Content);return Task.FromResult("Extracted note "+Inputs.Count);}
    }
}
