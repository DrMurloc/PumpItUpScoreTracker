using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.StaticFiles;
using ScoreTracker.Web.Components.Recaps;

namespace ScoreTracker.Web.Pages.Dev;

public sealed class MockedRecapModel(IWebHostEnvironment environment, IConfiguration configuration) : PageModel
{
    private const string Setting = "RecapMocks:Folder";

    public OpenedRecap Recap { get; private set; } = null!;

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (!environment.IsDevelopment()) context.Result = NotFound();
        else if (string.IsNullOrEmpty(configuration[Setting]))
            context.Result = Content($"{Setting} has to name the folder with the mocks' cast.json in it.");
    }

    public IActionResult OnGet(string who, string viewer = RecapCast.Self)
    {
        if (new RecapCast(configuration[Setting]!).Open(who, viewer) is not { } recap) return NotFound();

        Recap = recap;
        return Page();
    }

    public IActionResult OnGetPicture(string file)
    {
        var folder = Path.GetFullPath(configuration[Setting]!) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(folder, file));
        return path.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(path)
               && new FileExtensionContentTypeProvider().TryGetContentType(path, out var type)
            ? PhysicalFile(path, type)
            : NotFound();
    }
}
