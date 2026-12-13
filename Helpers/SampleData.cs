namespace BroudosKitchen.Helpers;

/// <summary>
/// Stage A only: the approved prototype's sample data, so the Razor views can be reviewed before the recipe
/// document type exists (stage C replaces this class with Umbraco content). Nothing here is invented: the texts
/// are the prototype's. Recipes the prototype shows only as a card have no ingredients or steps.
/// </summary>
public static class SampleData
{
    public record Ingredient(string Name, decimal? Quantity, string Unit, string? Note = null, string? QuantityText = null);

    public record IngredientGroup(string? Name, IReadOnlyList<Ingredient> Items);

    public record Recipe(
        string Slug,
        string Title,
        string Owner,
        string Category,
        string? Image,
        string? ImageAlt = null,
        IReadOnlyList<string>? Tags = null,
        string? CreditText = null,
        string? CreditUrl = null,
        decimal? YieldQuantity = null,
        string? YieldText = null,
        string? TotalTime = null,
        string? Difficulty = null,
        string? Kashrut = null,
        IReadOnlyList<IngredientGroup>? IngredientGroups = null,
        IReadOnlyList<string>? Steps = null,
        IReadOnlyList<string>? OwnerNotes = null,
        string? Tip = null,
        string? ScaleNote = null,
        DateOnly? Published = null,
        DateOnly? Updated = null);

    public static readonly IReadOnlyList<string> Categories =
        ["מאפים ולחמים", "בשרי", "עוף", "דגים", "מרקים", "סלטים", "תוספות", "קינוחים ועוגות"];

    public static readonly IReadOnlyList<string> PopularTags = ["שבת", "חגים", "קל_להכנה", "מאפים"];

    /// <summary>Home page "featured recipes" (in stage C: picked by the admin).</summary>
    public static readonly IReadOnlyList<string> Featured = ["honey-cake", "brownies", "challah", "orange-soup"];

    public static readonly IReadOnlyList<Recipe> Recipes =
    [
        new("challah", "חלות חגיגיות", "מאיה", "מאפים ולחמים", "challah.jpg", "חלות חגיגיות קלועות",
            Tags: ["חלות", "שבת", "ראש_השנה", "חגים"],
            CreditText: "בהשראת מתכון של בת חן חנושה",
            CreditUrl: "https://www.instagram.com/reel/DE6qA4bCjw7/",
            YieldQuantity: 2, YieldText: "חלות גדולות",
            TotalTime: "4–5 שעות", Difficulty: "בינונית", Kashrut: "פרווה",
            IngredientGroups:
            [
                new("לבצק",
                [
                    new("קמח חלה", 1, "ק\"ג"),
                    new("מים פושרים", 500, "מ\"ל"),
                    new("שמרים יבשים", 15, "גרם"),
                    new("סוכר", 100, "גרם"),
                    new("מלח", 2, "כפיות"),
                    new("ביצים", 2, ""),
                    new("שמן", 120, "מ\"ל"),
                ]),
                new("למריחה",
                [
                    new("דבש", 2, "כפות", "לא חובה, מוסיף טעם וצבע"),
                ]),
            ],
            Steps:
            [
                "שמים בקערה של המיקסר את הקמח ומעלים את יתר החומרים, ובסוף את המים.",
                "לשים כ־10 דקות עד שמתקבל בצק רך וגמיש.",
                "להוציא מקערת המיקסר וללוש ביד עוד כ־2 דקות.",
                "להחזיר לקערה מעט משומנת, לכסות במגבת רטובה ולתפוח עד שהבצק מכפיל את נפחו (כשעה).",
                "לחלק את הבצק לכדורים של כ־100 גרם, לכסות במגבת רטובה ולהמתין כ־10 דקות.",
                "לרדד כל כדור למלבן מוארך בערך 15×45 ס\"מ, ולגלגל לגליל דק באורך של כ־20 ס\"מ.",
                "לכסות במגבת רטובה ולתת לגלילים לנוח עוד כ־10 דקות.",
                "מעצבים את החלות באופן שרוצים ומניחים בתבנית מרופדת בנייר אפייה.",
                "מתפיחים שוב 20–45 דקות, עד שהחלות תופחות ונראות אווריריות.",
                "אופים בתנור שחומם מראש ל־180°C עליון ותחתון עם טורבו כ־20 דקות, ממרחים דבש ואופים עוד כ־20 דקות.",
                "אחרי שמוציאים מהתנור מניחים על רשת, מורחים במעט דבש ומכסים במגבת עד שמתקררות.",
            ],
            OwnerNotes:
            [
                "עדיף להשתמש בקמח חלה של \"נפלאות\".",
                "כמות המים יכולה להשתנות. אם הבצק יבש מדי, להוסיף עוד כ־2 כפות מים.",
                "לחלה רגילה, לא למרוח דבש למעלה אלא רק ביצה.",
                "ניתן להקפיא חלות לאחר האפייה.",
            ],
            Tip: "להברקה יפה, למרוח ביצה עם מעט חלב או מים, ולא להגזים בכמות כדי לשמור על מראה אחיד.",
            ScaleNote: "הכמויות הותאמו. זמני ההתפחה והאפייה וגודל התבנית לא השתנו, וייתכן שיידרשו התאמות.",
            Published: new DateOnly(2026, 9, 11), Updated: new DateOnly(2026, 9, 15)),
        new("asian-pulled-beef", "בשר מפורק אסייתי", "גלית", "בשרי", null),
        new("honey-cake", "עוגת דבש", "סבתא עתליה", "קינוחים ועוגות", "cake.jpg"),
        new("brownies", "בראוניז", "רני", "קינוחים ועוגות", "brownie.jpg"),
        new("orange-soup", "מרק כתום", "גלית", "מרקים", "soup.jpg"),
        new("steamed-bao-buns", "לחמניות באן מאודות", "גלית", "מאפים ולחמים", "buns.jpg"),
        new("lemon-vinaigrette", "ויניגרט חמצמץ על בסיס לימון", "רני", "סלטים", null),
        new("chipotle-aioli", "איולי צ'יפוטלה", "רני", "תוספות", null),
    ];

    public static Recipe? Find(string slug) => Recipes.FirstOrDefault(recipe => recipe.Slug == slug);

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
}
