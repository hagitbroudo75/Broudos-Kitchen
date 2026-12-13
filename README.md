# Broudo's Kitchen — אתר Umbraco

ספר המתכונים המשפחתי, בעברית בלבד. Umbraco 18.2 (.NET 10), באותו מבנה כמו אתר Broudo Holdings.
ההחלטות וההיקף: `CLAUDE.md`. האפיון המלא: `docs/Broudos_Kitchen_V11.docx`. אב-הטיפוס המאושר: `design/`.

## הרצה

הקוד נמצא כאן (iCloud), אבל האתר רץ מעותק מקומי: `~/Projects/BroudosKitchen-local`.

```bash
tools/sync-local.sh run    # מעתיק לעותק המקומי ומפעיל את האתר
```

- אתר: https://localhost:44383 (או http://localhost:56488)
- ממשק ניהול: https://localhost:44383/umbraco (אותו משתמש וסיסמה כמו בשאר האתרים)

בהפעלה הראשונה Umbraco מותקן לבד, uSync מייבא את סוגי העמודים, ונוצר עץ העמודים (`Seeding/PageTreeSeeder.cs`).

## עמודים

| כתובת | סוג | תבנית |
|---|---|---|
| `/` | `HomePage` | `Views/HomePage.cshtml` |
| `/about/` | `AboutPage` | אודות |
| `/recipes/` | `RecipesPage` | כל המתכונים, חיפוש וסינון (`?cat=`, `?q=`) |
| `/recipes/challah/` וכו׳ | `RecipePage` | עמוד מתכון |
| `/categories/` | `CategoriesPage` | קטגוריות |
| `/found-online/` | `FoundOnlinePage` | מצאנו ברשת ואהבנו |
| `/my-recipe-book/` | `MyRecipeBookPage` | ספר המתכונים שלי (`?tab=favourites`) |
| `/add-recipe/` | `AddRecipePage` | רוצים להוסיף מתכון? |

## מצב: שלב א׳

התבניות מציגות נתונים קבועים מ-`Helpers/SampleData.cs` (הטקסטים של אב-הטיפוס בלבד). בשלב ג׳ הם יוחלפו בתוכן מ-Umbraco.
שמירה במועדפים, הערות, התחברות והוספת מתכון עדיין לא עובדות.

## שינוי מודל התוכן

1. עורכים את `tools/generate_usync_content_model.py`.
2. מריצים `python3 tools/generate_usync_content_model.py`.
3. מפעילים מחדש. אחר כך כדאי להריץ uSync Export בממשק הניהול.

## בדיקת התבניות

`dotnet build` לא מקמפל את קובצי ה-cshtml. כדי לבדוק את כולם, מעתיקים את הפרויקט לתיקייה זמנית ומריצים
`dotnet build -p:RazorCompileOnBuild=true`.

## עדיין חסר

- תמונת המטבח המקורית ברזולוציה מלאה, ותמונות אמיתיות למתכונים.
- הטקסט המלא של עמוד אודות (מגלית).
- התוכן של "בשר מפורק אסייתי" ושל ששת המתכונים שמופיעים רק ככרטיס.
