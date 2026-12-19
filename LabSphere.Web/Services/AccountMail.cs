using System.Net;
using System.Net.Mail;
namespace LabSphere.Web.Services;

// Development pickup writes private mail outside wwwroot. Production requires SMTP.
public sealed class AccountMail(IConfiguration config, IWebHostEnvironment env, ILogger<AccountMail> logger)
{
    public string AbsoluteLink(string relative, HttpRequest request)
    {
        var origin = config["Mail:PublicOrigin"];
        if (string.IsNullOrWhiteSpace(origin) && env.IsDevelopment() && (request.Host.Host is "localhost" or "127.0.0.1"))
            origin = $"{request.Scheme}://{request.Host}";
        if (!relative.StartsWith('/') || relative.StartsWith("//") || !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "https" && !(env.IsDevelopment() && uri.IsLoopback && uri.Scheme == "http")) ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw new InvalidOperationException("Set Mail:PublicOrigin to the HTTPS public application origin.");
        return origin!.TrimEnd('/') + relative;
    }
    public async Task<bool> SendAsync(string to, string subject, string body)
    {
        try
        {
            if (env.IsDevelopment() && string.IsNullOrWhiteSpace(config["Mail:Host"]))
            {
                var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LabSphere", "DevMail");
                Directory.CreateDirectory(folder);
                await File.WriteAllTextAsync(Path.Combine(folder, $"{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.txt"), $"To: {to}\nSubject: {subject}\n\n{body}");
                logger.LogInformation("Development mail written to local pickup folder.");
                return true;
            }
            var host = config["Mail:Host"] ?? throw new InvalidOperationException("SMTP host required.");
            var from = config["Mail:From"] ?? throw new InvalidOperationException("SMTP sender required.");
            using var client = new SmtpClient(host, config.GetValue("Mail:Port", 587)) { EnableSsl = true, UseDefaultCredentials = false };
            var username = config["Mail:Username"];
            if (!string.IsNullOrWhiteSpace(username)) client.Credentials = new NetworkCredential(username, config["Mail:Password"]);
            using var message = new MailMessage(from, to, subject, body);
            // Retain a plain-text alternative for clients that disable HTML.
            var lines=body.Split('\n');var link=lines.LastOrDefault()?.Trim();
            if(Uri.TryCreate(link,UriKind.Absolute,out var actionUri)&&(actionUri.Scheme=="https"||(env.IsDevelopment()&&actionUri.IsLoopback&&actionUri.Scheme=="http")))
            {
                var safeTitle=WebUtility.HtmlEncode(subject);var safeBody=WebUtility.HtmlEncode(string.Join("\n",lines.Take(lines.Length-1))).Replace("\n","<br>");var safeLink=WebUtility.HtmlEncode(link);
                var html=$"""
                    <!doctype html><html lang="en"><body style="margin:0;background:#f3f6f7;color:#102b35;font-family:Arial,sans-serif">
                    <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr><td align="center" style="padding:24px">
                    <table role="presentation" width="100%" style="max-width:600px;background:white;border:1px solid #d9e3e6;border-radius:12px" cellpadding="0" cellspacing="0">
                    <tr><td style="background:#102b35;color:#91f3d9;padding:26px;font-size:26px;font-weight:bold">LabSphere <span style="font-size:12px;color:#d2e9e5">RESEARCH WORKSPACE</span></td></tr>
                    <tr><td style="padding:30px;line-height:1.65"><h1 style="font-size:24px;color:#102b35">{safeTitle}</h1><p>{safeBody}</p><p><a href="{safeLink}" style="display:inline-block;background:#08786d;color:#fff;padding:14px 24px;border-radius:8px;text-decoration:none;font-weight:bold">Continue securely</a></p><p style="font-size:13px;overflow-wrap:anywhere">If the button is unavailable, use this link:<br><a href="{safeLink}">{safeLink}</a></p><p style="font-size:13px;color:#526972">Do not forward this private link. If unexpected, contact your institutional administrator.</p></td></tr>
                    <tr><td style="padding:18px;background:#f3f6f7;color:#526972;font-size:12px">LabSphere · EXCELVANTA product initiative · Automated account notification</td></tr>
                    </table></td></tr></table></body></html>
                    """;
                message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(html,System.Text.Encoding.UTF8,"text/html"));
            }
            await client.SendMailAsync(message);
            return true;
        }
        catch (Exception ex)
        {
            // Avoid logging message content or token-bearing links.
            logger.LogWarning("Account mail delivery failed: {Type}", ex.GetType().Name);
            return false;
        }
    }
}
