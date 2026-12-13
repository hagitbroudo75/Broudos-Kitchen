# Broudo's Kitchen – project guide for Claude Code

A private family recipe website in Hebrew (RTL). Built on **Umbraco 18.2 (.NET 10)** – chosen 2026-12-13 to match the Broudo Holdings website (the original plan said 17 LTS).
Full product spec: `docs/Broudos_Kitchen_V11.docx` (45 sections). This file records the decisions taken since, and wins where the two differ.

## Ground rules
- UI language is Hebrew, `dir="rtl"` everywhere. Mixed Hebrew/English text must render correctly.
- Do not add features that are not listed under "V1 scope". Do not change the approved design without asking.
- Permissions are enforced on the server (controllers, queries, media/file access), never only by hiding UI.
- Recipe accuracy beats completeness: the AI import must never invent ingredients, quantities, times, temperatures, sources or images. Unknown fields stay empty and are not displayed.
- No secrets (connection strings, API keys) in the repository. Use user secrets / environment variables.
- The site must not be indexed: `noindex` meta + `robots.txt` disallow, while it is private.

## Design
- Approved static prototype: `design/` (`index.html`, `recipe.html`, `recipes.html`, `css/site.css`, `js/site.js`).
- Turn it into Razor views/partials (done in stage A, the project is in this folder – see README.md); keep the CSS tokens in `site.css` (`--navy #1C2E5E`, `--orange #E4572E`, `--cream #FBF7F1`).
- Fonts: Rubik (Hebrew headings), Assistant (body), Frank Ruhl Libre (Latin wordmark only).
- Approved design changes (2026-12-13): (1) small white-on-orange text uses `--orange-dark`, visible keyboard focus; (2) images served at full quality via the image cropper – the original kitchen photo is still needed; (3) no thumbnail row when there is no gallery; (4) on mobile only the pot menu (main nav hidden); (5) ingredient group headings; (6) custom scaling factor ("אחר"); (7) a separate Categories page; (8) missing pages (login, register, pending approval, account, about, found online, add recipe) are designed in the same style and shown before they are built.
- Images in `design/img/` are placeholders cropped from mockups. Replace with the original kitchen photo and real recipe photos.

## V1 scope (approved)
1. Accounts: Umbraco **Members**. Registration creates an unapproved member; the admin (Galit) approves in the backoffice; member gets an email when approved. Login persists on the device. Admin can suspend members.
2. Roles (Member Groups): `FamilyViewer` (can see the shared pool), `Publisher` (can publish to the shared pool without approval). Admin = backoffice user.
3. Recipe visibility, two options only in V1: **Only me** (default) or **Shared pool**. Private recipes are invisible to everyone else in lists, search, categories, home page and by direct URL – including their media and source files.
4. Recipe submission to the shared pool: Publisher → published immediately + admin notified. Other members → "awaiting approval" until the admin approves.
5. AI import: paste text / WhatsApp, upload Word, PDF, photo of a printed or handwritten recipe. Keep the original source file. AI produces a draft in the recipe structure + suggested categories/tags; the user reviews and approves. Manual entry without AI must also work. Treat uploaded content as untrusted (prompt-injection safe).
6. Recipe page per the design: title, owner name ("מתכון של …", may differ from uploader), credit/source link, categories, tags, facts (yield, total time, difficulty, kashrut), main image + thumbnails (orange pot placeholder when empty), ingredient groups, numbered steps, owner notes, tips.
7. Quantity scaling (½, original, ×2, custom factor) – display only, never changes stored data. Non-numeric amounts ("לפי הטעם") are not scaled. Times/temperatures/pan sizes are never scaled.
8. Cooking mode: large text, tick ingredients and steps, reset, Screen Wake Lock where supported.
9. Search (name, ingredients, text, categories, tags, owner) filtered by permissions at query time. Categories + hashtags-style tags managed by the admin.
10. Favourites (reference, not a copy). Comments on recipes the member can see, published immediately, editable/deletable by their author.
11. Print (clean print CSS) and Share (Web Share API / WhatsApp / copy link). "Suggest a correction" = `mailto:change-kitchen@broudo.co.il` with subject `שינוי מתכון – <recipe name>`.
12. Dates: "פורסם" (first publish) and "עודכן" (last content change only, not comments/favourites).
13. Admin can pick featured recipes for the home page and edit home/about texts without code.
14. Simple change log per recipe (who/when). Full restore UI is V2.

## Deferred to V2 (do not build now)
Sharing with specific people, personal collections, shopping lists, version restore UI, duplicate detection, external link checker, invite-only / open registration modes, notification digests, "found on the web" section beyond a simple list, recipe book export.
The data model should not block these later.

## Data model (proposal – confirm before building)
- Document Type `recipe` (under `recipes` container): title, slug, ownerName, uploaderMemberKey, visibility (`private`|`shared`), status (`draft`|`awaitingApproval`|`published`|`rejected`|`archived`), sourceType, creditName, creditUrl, yieldText, servings (number), prepMinutes, cookMinutes, totalText, difficulty, kashrut (`בשרי`|`חלבי`|`פרווה`), categories (picker), tags, mainImage, gallery, sourceFiles, ingredientGroups (Block List: group name + items {name, quantity number, quantityText, unit, note}), steps (Block List), ownerNotes, tips, servingNotes, publishedDate, contentUpdatedDate, featured.
- Private recipes' media and source files must be stored outside the public media path or served through an authorizing controller.
- Separate tables (EF Core / NPoco) for: favourites, comments, recipe change log, approval queue.

## Build stages
A. Design → Razor views with static data. B. Members, groups, registration + approval, permission checks. C. Recipe document type, recipe page, listing, categories, search. D. Add-recipe flow + AI import. E. Scaling, cooking mode, favourites, comments, print/share. F. Permission & privacy tests (spec §44), backup/restore test. G. Domain + launch.
Stop at the end of each stage and show the result before continuing.
