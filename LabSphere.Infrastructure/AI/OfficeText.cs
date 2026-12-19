using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace LabSphere.Infrastructure.AI;

// Never opens Office through COM, executes macros, resolves remote relationships or expands
// an archive to disk. Reads bounded XML parts and referenced raster media only.
public static class OfficeText
{
    public sealed record Section(string Label,string Text,IReadOnlyList<(string Name,byte[] Bytes)> Images,int UnsupportedImages);
    private static readonly XNamespace W="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace A="http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace R="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace P="http://schemas.openxmlformats.org/presentationml/2006/main";

    public static IReadOnlyList<Section> ExtractSections(byte[] bytes,string extension,CancellationToken ct)
    {
        using var input=new MemoryStream(bytes,false);
        using var archive=new ZipArchive(input,ZipArchiveMode.Read);
        var parts=new List<(string Path,string Label)>();
        if(extension==".docx")parts.Add(("word/document.xml","Document body"));
        else
        {
            var manifest=Read(archive,"ppt/presentation.xml");
            var relationships=Relationships(archive,"ppt/presentation.xml");
            var slides=manifest.Descendants(P+"sldId").Select(x=>(string?)x.Attribute(R+"id")).ToArray();
            if(slides.Length>60)throw new AiUnavailableException("This presentation exceeds 60 slides. Split it into smaller files.");
            for(int i=0;i<slides.Length;i++)
            {
                if(slides[i] is not string id||!relationships.TryGetValue(id,out var path)||!path.StartsWith("ppt/slides/",StringComparison.Ordinal))
                    throw new AiUnavailableException("A slide relationship is missing or unsupported.");
                parts.Add((path,$"Slide {i+1}"));
            }
        }
        var result=new List<Section>();int totalImages=0;
        foreach(var part in parts)
        {
            ct.ThrowIfCancellationRequested();
            var xml=Read(archive,part.Path);
            var n=extension==".docx"?W:A;
            string text=ExtractParagraphsAndTables(xml,n);
            var rels=Relationships(archive,part.Path);
            var images=new List<(string Name,byte[] Bytes)>();int unsupported=0;
            foreach(var id in xml.Descendants(A+"blip").Select(x=>(string?)x.Attribute(R+"embed")??(string?)x.Attribute(R+"link")).Where(x=>x!=null).Distinct())
            {
                ct.ThrowIfCancellationRequested();
                if(!rels.TryGetValue(id!,out var path)||!path.StartsWith(extension==".docx"?"word/media/":"ppt/media/",StringComparison.Ordinal)||
                    Path.GetExtension(path).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg")||archive.GetEntry(path) is not { } entry||
                    entry.Length>2*1024*1024||totalImages>=8)
                {unsupported++;continue;}
                using var stream=entry.Open();using var ms=new MemoryStream();stream.CopyTo(ms);
                images.Add((Path.GetFileName(path),ms.ToArray()));totalImages++;
            }
            result.Add(new(part.Label,text,images,unsupported));
        }
        return result;
    }

    private static string ExtractParagraphsAndTables(XDocument xml,XNamespace n)
    {
        string Text(XElement el)=>string.Concat(el.Descendants(n+"t").Select(t=>t.Value)).Trim();
        var output=new List<string>();
        foreach(var item in xml.Descendants().Where(x=>x.Name==n+"p"||x.Name==n+"tbl"))
        {
            if(item.Ancestors(n+"tbl").Any())continue;
            if(item.Name==n+"p"){var t=Text(item);if(t.Length>0)output.Add(t);continue;}
            output.Add("[Table]");
            foreach(var row in item.Elements(n+"tr"))
            {
                var cells=row.Elements(n+"tc").Select(cell=>string.Join(" / ",cell.Descendants(n+"p").Select(Text)).Replace("|","/"));
                output.Add("| "+string.Join(" | ",cells)+" |");
            }
            output.Add("[End table]");
        }
        return string.Join("\n",output);
    }

    private static XDocument Read(ZipArchive archive,string path)
    {
        var entry=archive.GetEntry(path)??throw new AiUnavailableException("A required Office XML part is missing.");
        if(entry.Length>4*1024*1024)throw new AiUnavailableException("An Office XML part exceeds the analysis limit.");
        using var stream=entry.Open();
        using var reader=XmlReader.Create(stream,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=4000000});
        return XDocument.Load(reader);
    }
    private static Dictionary<string,string> Relationships(ZipArchive archive,string part)
    {
        var dir=part[..(part.LastIndexOf('/')+1)];
        var relPath=dir+"_rels/"+Path.GetFileName(part)+".rels";
        var result=new Dictionary<string,string>(StringComparer.Ordinal);
        if(archive.GetEntry(relPath) is null)return result;
        foreach(var e in Read(archive,relPath).Root!.Elements())
        {
            var id=(string?)e.Attribute("Id");var target=(string?)e.Attribute("Target");
            if(string.IsNullOrWhiteSpace(id)||string.IsNullOrWhiteSpace(target)||((string?)e.Attribute("TargetMode"))=="External"||target.Contains('\\')||target.Contains(':'))continue;
            var uri=new Uri(new Uri("https://package.invalid/"+part),target);
            if(uri.Host!="package.invalid"||uri.Scheme!="https")continue;
            var normalized=Uri.UnescapeDataString(uri.AbsolutePath).TrimStart('/');
            if(normalized.Contains("..")||normalized.Contains('\\'))continue;
            result.TryAdd(id,normalized);
        }
        return result;
    }
}
