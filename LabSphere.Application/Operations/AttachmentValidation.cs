using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
namespace LabSphere.Application.Operations;
public static class AttachmentValidation
{
    public static bool TryValidate(string name,byte[] bytes,int maxBytes,out string error)
    {
        error="File type, contents or size are not supported.";
        if(string.IsNullOrWhiteSpace(name)||name.Length>200||name.IndexOfAny(['/', '\\', ':'])>=0||name.Any(char.IsControl)||bytes.Length==0||bytes.Length>maxBytes)return false;
        var ext=Path.GetExtension(name).ToLowerInvariant();
        var data=bytes.AsSpan();
        if(ext==".pdf")return data.StartsWith("%PDF-"u8);
        if(ext==".png")
        {
            if(data.Length<33||!data.StartsWith(new byte[]{137,80,78,71,13,10,26,10})||!data.Slice(12,4).SequenceEqual("IHDR"u8))return false;
            var w=BinaryPrimitives.ReadUInt32BigEndian(data.Slice(16,4));var h=BinaryPrimitives.ReadUInt32BigEndian(data.Slice(20,4));return w>0&&h>0&&w<=8192&&h<=8192&&(ulong)w*h<=24000000;
        }
        if(ext is ".jpeg" or ".jpg")return ValidJpeg(data);
        if(ext is ".txt" or ".csv")
        {
            try{var text=new UTF8Encoding(false,true).GetString(bytes);return !text.Any(c=>char.IsControl(c)&&c is not ('\r' or '\n' or '\t'));}catch(DecoderFallbackException){return false;}
        }
        if(ext is not (".docx" or ".pptx"))return false;
        try
        {
            using var input=new MemoryStream(bytes,false);using var archive=new ZipArchive(input,ZipArchiveMode.Read);
            if(archive.Entries.Count>1000||archive.Entries.Sum(e=>e.Length)>32*1024*1024||archive.Entries.Any(e=>e.Length>8*1024*1024||e.FullName.Contains("..")||e.FullName.Contains('\\')||e.FullName.Contains("vbaProject",StringComparison.OrdinalIgnoreCase)||e.FullName.Contains("embeddings/",StringComparison.OrdinalIgnoreCase)))return false;
            return archive.GetEntry("[Content_Types].xml") is not null && archive.GetEntry(ext==".docx"?"word/document.xml":"ppt/presentation.xml") is not null;
        }
        catch(Exception e) when(e is InvalidDataException or IOException or OverflowException){return false;}
    }
    private static bool ValidJpeg(ReadOnlySpan<byte> data)
    {
        if(data.Length<12||data[0]!=255||data[1]!=216)return false;
        int i=2;
        while(i+4<data.Length)
        {
            if(data[i++]!=255)return false;while(i<data.Length&&data[i]==255)i++;if(i>=data.Length)return false;byte marker=data[i++];
            if(marker is 0xd9 or 0xda)return false;
            if(marker is 0xd8 or 0x01 or >=0xd0 and <=0xd7)continue;
            if(i+2>data.Length)return false;int len=BinaryPrimitives.ReadUInt16BigEndian(data.Slice(i,2));if(len<2||i+len>data.Length)return false;
            if(marker is 0xc0 or 0xc1 or 0xc2 or 0xc3 or 0xc5 or 0xc6 or 0xc7 or 0xc9 or 0xca or 0xcb or 0xcd or 0xce or 0xcf)
            {if(len<8)return false;int h=BinaryPrimitives.ReadUInt16BigEndian(data.Slice(i+3,2));int w=BinaryPrimitives.ReadUInt16BigEndian(data.Slice(i+5,2));return w>0&&h>0&&w<=8192&&h<=8192&&(long)w*h<=24000000&&data[^2]==255&&data[^1]==217;}
            i+=len;
        }
        return false;
    }
}
