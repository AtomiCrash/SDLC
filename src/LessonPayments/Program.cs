using Microsoft.AspNetCore.Mvc;

if (args.Contains("--check")) { Checks.Run(); return; }
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<LessonDemo>();
var app = builder.Build();
app.MapDefaultControllerRoute();
app.Run();

[AutoValidateAntiforgeryToken]
public class HomeController(LessonDemo model) : Controller
{
    [HttpGet]
    public IActionResult Index() => View(model.Snapshot());

    [HttpPost]
    public IActionResult Change(string operation, int id, int days)
    {
        try { TempData["Status"] = model.Change(operation,id,days); }
        catch (InvalidOperationException e) { TempData["Status"] = e.Message; }
        return RedirectToAction(nameof(Index));
    }
}
