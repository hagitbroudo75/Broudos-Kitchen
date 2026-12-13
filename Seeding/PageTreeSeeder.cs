using BroudosKitchen.Helpers;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace BroudosKitchen.Seeding;

/// <summary>
/// Development, or when Kitchen:SeedPages is on (the server's first start). Creates the page tree (Home, the
/// section pages and, in stage A, one page per sample recipe) so every Razor template has a URL. Pages that already
/// exist are left alone. The node names are English so the URLs are readable (/recipes/challah); the Hebrew titles
/// come from the views.
/// </summary>
public class PageTreeSeeder : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private static readonly (string Name, string Alias)[] SectionPages =
    [
        ("About", "AboutPage"),
        ("Recipes", "RecipesPage"),
        ("Categories", "CategoriesPage"),
        ("Found Online", "FoundOnlinePage"),
        ("My Recipe Book", "MyRecipeBookPage"),
        ("Add Recipe", "AddRecipePage"),
    ];

    private readonly IHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly IContentService _contentService;
    private readonly IContentTypeService _contentTypeService;
    private readonly ITemplateService _templateService;
    private readonly ILogger<PageTreeSeeder> _logger;

    public PageTreeSeeder(
        IHostEnvironment environment,
        IConfiguration configuration,
        IContentService contentService,
        IContentTypeService contentTypeService,
        ITemplateService templateService,
        ILogger<PageTreeSeeder> logger)
    {
        _environment = environment;
        _configuration = configuration;
        _contentService = contentService;
        _contentTypeService = contentTypeService;
        _templateService = templateService;
        _logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment() && !_configuration.GetValue<bool>("Kitchen:SeedPages"))
        {
            return;
        }

        if (_contentTypeService.Get("HomePage") is null || await _templateService.GetAsync("HomePage") is null)
        {
            _logger.LogWarning("Broudo's Kitchen seeding skipped: document types or templates were not imported yet. Restart after the uSync import.");
            return;
        }

        try
        {
            var created = 0;
            var home = _contentService.GetRootContent().FirstOrDefault(item => item.ContentType.Alias == "HomePage");
            if (home is null)
            {
                home = await CreatePageAsync("Home", "HomePage", Umbraco.Cms.Core.Constants.System.Root);
                created++;
            }

            var children = Children(home.Id);
            foreach (var (name, alias) in SectionPages.Where(page => children.All(child => child.ContentType.Alias != page.Alias)))
            {
                children.Add(await CreatePageAsync(name, alias, home.Id));
                created++;
            }

            var recipes = children.First(child => child.ContentType.Alias == "RecipesPage");
            var existing = Children(recipes.Id).Select(child => child.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var recipe in SampleData.Recipes)
            {
                var name = NodeName(recipe.Slug);
                if (!existing.Contains(name))
                {
                    await CreatePageAsync(name, "RecipePage", recipes.Id);
                    created++;
                }
            }

            if (created > 0)
            {
                _logger.LogInformation("Broudo's Kitchen seeding created {Count} pages.", created);
            }
        }
        catch (Exception exception)
        {
            // Never stop the site from starting because of the seeding
            _logger.LogError(exception, "Broudo's Kitchen seeding failed.");
        }
    }

    /// <summary>"asian-pulled-beef" → "Asian Pulled Beef" (Umbraco turns it back into the same URL segment).</summary>
    private static string NodeName(string slug)
        => string.Join(' ', slug.Split('-').Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

    private List<IContent> Children(int parentId)
        => _contentService.GetPagedChildren(parentId, 0, 500, out _).ToList();

    private async Task<IContent> CreatePageAsync(string name, string alias, int parentId)
    {
        var content = _contentService.Create(name, parentId, alias);
        content.TemplateId = (await _templateService.GetAsync(alias))?.Id;
        _contentService.Save(content);
        _contentService.Publish(content, ["*"]);
        return content;
    }
}

public class PageTreeSeederComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, PageTreeSeeder>();
}
