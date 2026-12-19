# Static verification results

The following results apply only to representative static HTML rendered with the actual CSS and JavaScript. The Razor compiler, runtime controllers, SMTP, cookies and SQL Server were not executed. External SVG symbols were inlined for the sandbox preview, which blocks navigations to local HTTP/file origins.

```text
landing @ 360px: no page overflow
landing @ 768px: no page overflow
landing @ 1440px: no page overflow
login @ 360px: no page overflow
login @ 768px: no page overflow
login @ 1440px: no page overflow
dashboard @ 360px: no page overflow
dashboard @ 768px: no page overflow
dashboard @ 1440px: no page overflow
Dashboard theme toggle: pass (storage persistence not exercised in static preview)
Mobile sidebar open/Escape: pass
Mobile public navigation open/Escape: pass
Password visibility toggle: pass
Browser JavaScript errors: 0
```

The .NET build and test commands must still be executed on your local development computer.
