using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Web.Common;
using Umbraco.Extensions;

namespace BroudosKitchen.Helpers;

public record Ingredient(string Name, decimal? Quantity, string? QuantityText, string Unit, string? Note);

public record IngredientGroup(string? Name, IReadOnlyList<Ingredient> Items);

/// <summary>A recipe page's content, as the views show it. Empty fields are null or empty lists (and are not shown).</summary>
public record Recipe(
    IPublishedContent Page,
    string Title,
    string Url,
    string? Owner,
    IReadOnlyList<string> Categories,
    IReadOnlyList<string> Tags,
    MediaWithCrops? MainImage,
    string ImageAlt,
    IReadOnlyList<MediaWithCrops> Gallery,
    string? CreditText,
    string? CreditUrl,
    decimal? YieldQuantity,
    string? YieldText,
    string? TotalTime,
    string? Difficulty,
    string? Kashrut,
    IReadOnlyList<IngredientGroup> IngredientGroups,
    string? ScaleNote,
    IReadOnlyList<string> Steps,
    IReadOnlyList<string> OwnerNotes,
    string? Tip,
    DateTime? Published,
    DateTime? Updated)
{
    public string? Category => Categories.FirstOrDefault();

    public bool HasFacts => YieldText is not null || YieldQuantity is not null || TotalTime is not null || Difficulty is not null || Kashrut is not null;

    public bool HasBody => IngredientGroups.Any(group => group.Items.Count > 0) || Steps.Count > 0;
}

public static class Recipes
{
    public static List<IPublishedContent> RecipePages(this UmbracoHelper umbraco)
        => umbraco.Section("RecipesPage")?.Children().Where(page => page.ContentType.Alias == "RecipePage").ToList() ?? [];

    /// <summary>All recipes, newest first (by publication date, then by creation).</summary>
    public static List<Recipe> AllRecipes(this UmbracoHelper umbraco)
        => umbraco.RecipePages().Select(page => page.ToRecipe())
            .OrderByDescending(recipe => recipe.Published ?? recipe.Page.CreateDate)
            .ToList();

    public static List<IPublishedContent> Categories(this UmbracoHelper umbraco)
        => umbraco.Section("CategoriesPage")?.Children().Where(page => page.ContentType.Alias == "CategoryPage").ToList() ?? [];

    public static Recipe ToRecipe(this IPublishedContent page) => new(
        Page: page,
        Title: page.Name,
        Url: page.Url(),
        Owner: Text(page, "ownerName"),
        Categories: page.Value<IEnumerable<IPublishedContent>>("categories")?.Select(category => category.Name).ToList() ?? [],
        Tags: page.Value<IEnumerable<string>>("tags")?.Select(tag => tag.TrimStart('#')).Where(tag => tag.Length > 0).ToList() ?? [],
        MainImage: page.Value<MediaWithCrops>("mainImage"),
        ImageAlt: Text(page, "mainImageAlt") ?? page.Name,
        Gallery: page.Value<IEnumerable<MediaWithCrops>>("gallery")?.ToList() ?? [],
        CreditText: Text(page, "creditText"),
        CreditUrl: Text(page, "creditUrl"),
        YieldQuantity: page.Value<decimal?>("yieldQuantity") is { } quantity && quantity > 0 ? quantity : null,
        YieldText: Text(page, "yieldText"),
        TotalTime: Text(page, "totalTime"),
        Difficulty: Text(page, "difficulty"),
        Kashrut: Text(page, "kashrut"),
        IngredientGroups: page.Value<BlockListModel>("ingredientGroups")?.Select(block => new IngredientGroup(
            Text(block.Content, "groupName"),
            block.Content.Value<BlockListModel>("items")?.Select(item => new Ingredient(
                Text(item.Content, "name") ?? "",
                item.Content.Value<decimal?>("quantity") is { } q && q > 0 ? q : null,
                Text(item.Content, "quantityText"),
                Text(item.Content, "unit") ?? "",
                Text(item.Content, "note"))).Where(item => item.Name != "").ToList() ?? [])).ToList() ?? [],
        ScaleNote: Text(page, "scaleNote"),
        Steps: page.Value<BlockListModel>("steps")?.Select(block => Text(block.Content, "text")).OfType<string>().ToList() ?? [],
        OwnerNotes: Lines(Text(page, "ownerNotes")),
        Tip: Text(page, "tip"),
        Published: Date(page, "publishedDate"),
        Updated: Date(page, "contentUpdatedDate"));

    /// <summary>The image at a fixed size and ratio (cropped), for cards and tiles.</summary>
    public static string? Crop(this MediaWithCrops? image, int width, int height)
        => image?.GetCropUrl(width: width, height: height);

    /// <summary>The image scaled to a width, for the large photos.</summary>
    public static string? Sized(this MediaWithCrops? image, int width)
        => image?.GetCropUrl(width: width);

    /// <summary>"1½", "2", "0.3": the quantity as the scaling script writes it.</summary>
    public static string FormatQuantity(decimal value)
    {
        var whole = Math.Floor(value);
        var fraction = value - whole;
        var prefix = whole == 0 ? "" : whole.ToString("0");
        return fraction switch
        {
            0 => whole.ToString("0"),
            0.5m => prefix + "½",
            0.25m => prefix + "¼",
            0.75m => prefix + "¾",
            _ => value.ToString("0.#"),
        };
    }

    public static string? Text(IPublishedElement content, string alias)
        => content.Value<string>(alias) is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    /// <summary>The non-empty lines of a multi-line text field.</summary>
    public static List<string> Lines(string? text)
        => text?.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToList() ?? [];

    private static DateTime? Date(IPublishedElement content, string alias)
        => content.Value<DateTime>(alias) is var date && date > DateTime.MinValue ? date : null;
}
