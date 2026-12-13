using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Web.Common;
using Umbraco.Extensions;

namespace BroudosKitchen.Helpers;

/// <summary>Site-wide page lookups.</summary>
public static class Site
{
    public static IPublishedContent? Home(this UmbracoHelper umbraco)
        => umbraco.ContentAtRoot().FirstOrDefault(item => item.ContentType.Alias == "HomePage");

    /// <summary>The first page of a type directly under the home page (e.g. "RecipesPage").</summary>
    public static IPublishedContent? Section(this UmbracoHelper umbraco, string alias)
        => umbraco.Home()?.Children().FirstOrDefault(page => page.ContentType.Alias == alias);

    /// <summary>The URL of a section page, or "#" when the page does not exist (yet).</summary>
    public static string SectionUrl(this UmbracoHelper umbraco, string alias)
        => umbraco.Section(alias)?.Url() ?? "#";

    /// <summary>The recipe page with this URL segment, e.g. "challah".</summary>
    public static IPublishedContent? RecipePage(this UmbracoHelper umbraco, string slug)
        => umbraco.Section("RecipesPage")?.Children().FirstOrDefault(page => page.UrlSegment == slug);

    public static string RecipeUrl(this UmbracoHelper umbraco, string slug)
        => umbraco.RecipePage(slug)?.Url() ?? "#";

    /// <summary>The all-recipes page filtered by a category, a tag (#…) or a search term.</summary>
    public static string RecipesUrl(this UmbracoHelper umbraco, string? category = null, string? query = null)
    {
        var url = umbraco.SectionUrl("RecipesPage");
        if (category is { Length: > 0 })
        {
            return url + "?cat=" + Uri.EscapeDataString(category);
        }

        return query is { Length: > 0 } ? url + "?q=" + Uri.EscapeDataString(query) : url;
    }
}
