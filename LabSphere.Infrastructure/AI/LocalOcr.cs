using System.Diagnostics;
using Microsoft.Extensions.Configuration;

namespace LabSphere.Infrastructure.AI;

// Optional, administrator-installed local executables. No command shell, user-supplied
// arguments, internet upload or external URLs. Temporary files use random private paths.
public sealed class LocalOcr(IConfiguration config)
{
    private string? Tesseract=>config["AI:Ocr:TesseractPath"];
    private string? Poppler=>config["AI:Ocr:PdfToPpmPath"];
    private static bool Installed(string? path)=>!string.IsNullOrWhiteSpace(path)&&Path.IsPathFullyQualified(path)&&File.Exists(path);
    public bool ImageConfigured=>config.GetValue<bool>("AI:Ocr:Enabled")&&Installed(Tesseract);
    public bool PdfConfigured=>ImageConfigured&&Installed(Poppler);

    public async Task<string> ImageAsync(byte[] bytes,string extension,CancellationToken ct)
    {
        if(!ImageConfigured)throw new AiUnavailableException("Local OCR is not configured. Ask your administrator or choose an approved vision model.");
        var dir=Directory.CreateTempSubdirectory("labsphere-ocr-");
        try
        {
            var path=Path.Combine(dir.FullName,"image"+(extension==".png"?".png":".jpg"));
            await File.WriteAllBytesAsync(path,bytes,ct);
            return await Run(Tesseract!,[path,"stdout","-l","eng"],ct);
        }
        finally{Cleanup(dir);}
    }

    public async Task<string> PdfPageAsync(byte[] bytes,int page,CancellationToken ct)
    {
        if(!PdfConfigured)throw new AiUnavailableException("Scanned PDF OCR requires local Tesseract and Poppler configured by your administrator.");
        var dir=Directory.CreateTempSubdirectory("labsphere-ocr-");
        try
        {
            var source=Path.Combine(dir.FullName,"document.pdf");var prefix=Path.Combine(dir.FullName,"page");
            await File.WriteAllBytesAsync(source,bytes,ct);
            var number=page.ToString(System.Globalization.CultureInfo.InvariantCulture);
            await Run(Poppler!,["-f",number,"-l",number,"-scale-to","2000","-png","-singlefile",source,prefix],ct);
            var rendered=prefix+".png";
            if(!File.Exists(rendered)||new FileInfo(rendered).Length>12*1024*1024)throw new AiUnavailableException("A scanned PDF page could not be rendered safely.");
            return await Run(Tesseract!,[rendered,"stdout","-l","eng"],ct);
        }
        finally{Cleanup(dir);}
    }

    private static void Cleanup(DirectoryInfo dir){try{dir.Delete(true);}catch(IOException){}catch(UnauthorizedAccessException){}}
    private static async Task<string> Run(string executable,IReadOnlyList<string> args,CancellationToken ct)
    {
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
        var start=new ProcessStartInfo(executable){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        foreach(var arg in args)start.ArgumentList.Add(arg);
        using var process=new Process{StartInfo=start};
        try
        {
            if(!process.Start())throw new AiUnavailableException("The local OCR tool could not start.");
            var output=process.StandardOutput.ReadToEndAsync(limit.Token);
            var errors=process.StandardError.ReadToEndAsync(limit.Token);
            await process.WaitForExitAsync(limit.Token);
            var result=await output;await errors;
            if(process.ExitCode!=0)throw new AiUnavailableException("Local OCR failed to read the page. Check the file and OCR installation.");
            if(result.Length>120000)throw new AiUnavailableException("OCR output exceeds the analysis limit.");
            return result.Trim();
        }
        catch(OperationCanceledException) when(!ct.IsCancellationRequested){throw new AiUnavailableException("Local OCR timed out. Split the document or try a smaller scan.");}
        catch(System.ComponentModel.Win32Exception){throw new AiUnavailableException("The local OCR tool could not start. Check its configured path.");}
        finally{try{if(!process.HasExited)process.Kill(true);}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}}
    }
}
