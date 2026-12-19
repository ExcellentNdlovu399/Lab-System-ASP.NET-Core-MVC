using System.Text;
using LabSphere.Application.AI;
using LabSphere.Application.Operations;
using UglyToad.PdfPig;

namespace LabSphere.Infrastructure.AI;

public sealed record EvidencePart(string Label,string Text,string? ImageBase64=null,string? Mime=null);
public sealed record EvidenceDocument(string Name,AiSource Source,IReadOnlyList<EvidencePart> Parts);

public sealed class EvidenceExtractor(LocalOcr ocr)
{
    public const int MaxFileBytes=4*1024*1024, MaxFiles=4, MaxTotalBytes=12*1024*1024;
    public const int MaxText=120000, MaxVisuals=8, MaxImageBytes=12*1024*1024;
    public bool OcrConfigured=>ocr.PdfConfigured;

    public async Task<EvidenceDocument> ExtractAsync(DocumentBytes file,AiSource source,bool vision,CancellationToken ct)
    {
        if(!AttachmentValidation.TryValidate(file.Name,file.Data,MaxFileBytes,out var error))throw new AiUnavailableException(error+" ("+file.Name+")");
        var ext=Path.GetExtension(file.Name).ToLowerInvariant();
        var parts=new List<EvidencePart>();int textCount=0;
        void Add(string label,string text)
        {
            textCount+=text.Length;
            if(textCount>MaxText)throw new AiUnavailableException("Extracted text exceeds 120,000 characters. Split "+file.Name+" into smaller files.");
            if(!string.IsNullOrWhiteSpace(text))parts.Add(new(label,text));
        }
        async Task AddImage(string label,string name,byte[] bytes)
        {
            var suffix=Path.GetExtension(name).ToLowerInvariant();
            if(!AttachmentValidation.TryValidate(name,bytes,MaxFileBytes,out _)){Add(label,"[Unsupported or invalid image; not interpreted.]");return;}
            if(vision)parts.Add(new(label,"Analyse visible evidence, including labels and values that can be read. State uncertainty.",Convert.ToBase64String(bytes),suffix==".png"?"image/png":"image/jpeg"));
            else if(ocr.ImageConfigured)
            {
                var recognized=await ocr.ImageAsync(bytes,suffix,ct);
                Add(label,"[OCR text only; visual details not interpreted]\n"+(recognized.Length==0?"No readable text detected.":recognized));
            }
            else if(ext is ".png" or ".jpg" or ".jpeg")throw new AiUnavailableException("Choose an approved vision model for image analysis, or configure local OCR for image text.");
            else Add(label,"[Embedded image not interpreted: choose a vision model or enable OCR.]");
        }

        try
        {
            if(ext is ".txt" or ".csv")Add(ext==".csv"?"CSV rows":"Text",Encoding.UTF8.GetString(file.Data));
            else if(ext is ".png" or ".jpg" or ".jpeg")await AddImage("Uploaded image",file.Name,file.Data);
            else if(ext is ".docx" or ".pptx")
            {
                foreach(var section in OfficeText.ExtractSections(file.Data,ext,ct))
                {
                    Add(section.Label,section.Text);
                    foreach(var image in section.Images)await AddImage(section.Label+" · "+image.Name,image.Name,image.Bytes);
                    if(section.UnsupportedImages>0)Add(section.Label,$"[{section.UnsupportedImages} image(s) skipped: unsupported format, external link, size or image limit.]");
                }
            }
            else if(ext==".pdf")
            {
                using var pdf=PdfDocument.Open(file.Data);
                if(pdf.NumberOfPages>60)throw new AiUnavailableException("This PDF exceeds 60 pages. Split it into smaller files.");
                bool hasReadablePdfText=false;
                for(int i=1;i<=pdf.NumberOfPages;i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var content=pdf.GetPage(i).Text;
                    if(content.Count(char.IsLetterOrDigit)<10)
                    {
                        if(!ocr.PdfConfigured)
                        {
                            Add($"Page {i}","[Low text density; a scan or blank page may be present. OCR is not configured.]\n"+content);
                            continue;
                        }
                        var recognized=await ocr.PdfPageAsync(file.Data,i,ct);
                        hasReadablePdfText|=recognized.Any(char.IsLetterOrDigit);
                        Add($"Page {i} · OCR","[OCR may misread symbols, columns or handwriting]\n"+(recognized.Length>0?recognized:"No readable text detected."));
                    }
                    else {hasReadablePdfText=true;Add($"Page {i}",content);}
                }
                if(!hasReadablePdfText)throw new AiUnavailableException(ocr.PdfConfigured?"The PDF contains no reliably readable text after OCR. Supply a clearer scan.":"The PDF contains no reliably readable text. Configure scanned-PDF OCR or supply a searchable PDF.");
            }
            if(parts.Count==0)throw new AiUnavailableException("No readable evidence was found in "+file.Name+".");
            return new(file.Name,source,parts);
        }
        catch(OperationCanceledException){throw;}
        catch(AiUnavailableException){throw;}
        catch(Exception e) when(e is not OutOfMemoryException){throw new AiUnavailableException("The file could not be safely parsed: "+file.Name+". Use a valid supported, unencrypted format.");}
    }
}
