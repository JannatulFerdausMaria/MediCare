using System.Text.RegularExpressions;
using MediCare.Facade.Implementation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.UI.Controllers;

/// <summary>
/// Task 20: "Test Inbox" for development. Shows the emails that the Sandbox email sender saved
/// (App_Data/notification-outbox), with clickable links, so reset / verify links can be tested
/// without opening files. Works ONLY in the Development environment; everywhere else it is 404.
/// </summary>
[AllowAnonymous]
[Route("dev/inbox")]
public class TestInboxController : Controller
{
    private const int MaxEmails = 20;

    private readonly IWebHostEnvironment _environment;
    private readonly SandboxOutbox _outbox;

    public TestInboxController(IWebHostEnvironment environment, SandboxOutbox outbox)
    {
        _environment = environment;
        _outbox = outbox;
    }

    // GET /dev/inbox?to=someone@example.com
    [HttpGet("")]
    public IActionResult Index(string? to)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        var emails = new List<TestInboxEmail>();

        if (Directory.Exists(_outbox.Folder))
        {
            foreach (var file in new DirectoryInfo(_outbox.Folder).GetFiles("email-*.eml")
                         .OrderByDescending(f => f.LastWriteTimeUtc))
            {
                var email = Read(file);

                if (!string.IsNullOrWhiteSpace(to)
                    && !email.To.Contains(to.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                emails.Add(email);
                if (emails.Count >= MaxEmails) break;
            }
        }

        ViewData["To"] = to?.Trim();
        return View(emails);
    }

    // Header lines until the first empty line, then the body.
    private static TestInboxEmail Read(FileInfo file)
    {
        var lines = System.IO.File.ReadAllLines(file.FullName);
        var email = new TestInboxEmail { SavedAt = file.LastWriteTime };
        var i = 0;

        for (; i < lines.Length && lines[i].Length > 0; i++)
        {
            if (lines[i].StartsWith("To:")) email.To = lines[i][3..].Trim().Trim('<', '>');
            else if (lines[i].StartsWith("Subject:")) email.Subject = lines[i][8..].Trim();
        }

        email.Body = string.Join("\n", lines.Skip(i + 1)).Trim();
        return email;
    }
}

public class TestInboxEmail
{
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime SavedAt { get; set; }

    private static readonly Regex LinkPattern = new(@"https?://\S+", RegexOptions.Compiled);

    // Body as text, with every link as a button. Everything else is HTML-encoded.
    public IEnumerable<(string Text, bool IsLink)> Parts()
    {
        var last = 0;

        foreach (Match match in LinkPattern.Matches(Body))
        {
            if (match.Index > last) yield return (Body[last..match.Index], false);
            yield return (match.Value, true);
            last = match.Index + match.Length;
        }

        if (last < Body.Length) yield return (Body[last..], false);
    }
}
