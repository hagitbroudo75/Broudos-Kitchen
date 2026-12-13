using System.Text.Json;
using System.Text.Json.Nodes;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;
using File = System.IO.File;

namespace BroudosKitchen.Seeding;

/// <summary>
/// Development, or when Kitchen:SeedContent is on (the server's first start). Loads Seeding/DefaultContent.json:
/// creates the pages, categories and recipes that don't exist yet, with their content, and uploads the images in
/// Seeding/Media. Documents that already exist are never changed, so content edited in the backoffice is kept.
/// Values go through the same editing service as the backoffice, in the backoffice's (editor) format.
/// </summary>
public class ContentSeeder : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private const string FileName = "Seeding/DefaultContent.json";
    private const string MediaFolder = "Seeding/Media";
    private static readonly Guid UserKey = Constants.Security.SuperUserKey;
    // The content doesn't vary by language: publish with no culture (a wildcard is rejected)
    private static readonly string[] Invariant = [];

    private readonly IHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly IContentService _contentService;
    private readonly IContentEditingService _contentEditingService;
    private readonly IContentTypeService _contentTypeService;
    private readonly ITemplateService _templateService;
    private readonly IMediaService _mediaService;
    private readonly MediaFileManager _mediaFileManager;
    private readonly MediaUrlGeneratorCollection _mediaUrlGenerators;
    private readonly IShortStringHelper _shortStringHelper;
    private readonly IContentTypeBaseServiceProvider _contentTypeBaseServiceProvider;
    private readonly ILogger<ContentSeeder> _logger;

    /// <summary>"media:file.jpg", "category:name", "recipe:urlName" → the key of that media item or document.</summary>
    private readonly Dictionary<string, Guid> _refs = new(StringComparer.OrdinalIgnoreCase);

    public ContentSeeder(
        IHostEnvironment environment,
        IConfiguration configuration,
        IContentService contentService,
        IContentEditingService contentEditingService,
        IContentTypeService contentTypeService,
        ITemplateService templateService,
        IMediaService mediaService,
        MediaFileManager mediaFileManager,
        MediaUrlGeneratorCollection mediaUrlGenerators,
        IShortStringHelper shortStringHelper,
        IContentTypeBaseServiceProvider contentTypeBaseServiceProvider,
        ILogger<ContentSeeder> logger)
    {
        _environment = environment;
        _configuration = configuration;
        _contentService = contentService;
        _contentEditingService = contentEditingService;
        _contentTypeService = contentTypeService;
        _templateService = templateService;
        _mediaService = mediaService;
        _mediaFileManager = mediaFileManager;
        _mediaUrlGenerators = mediaUrlGenerators;
        _shortStringHelper = shortStringHelper;
        _contentTypeBaseServiceProvider = contentTypeBaseServiceProvider;
        _logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment() && !_configuration.GetValue<bool>("Kitchen:SeedContent"))
        {
            return;
        }

        var path = Path.Combine(_environment.ContentRootPath, FileName);
        if (_contentTypeService.Get("HomePage") is null || !File.Exists(path))
        {
            _logger.LogWarning("Broudo's Kitchen seeding skipped: the document types were not imported yet, or {File} is missing.", FileName);
            return;
        }

        try
        {
            await SeedAsync(JsonNode.Parse(await File.ReadAllTextAsync(path, cancellationToken))!.AsObject());
        }
        catch (Exception exception)
        {
            // Never stop the site from starting because of the default content
            _logger.LogError(exception, "Broudo's Kitchen seeding failed.");
        }
    }

    private async Task SeedAsync(JsonObject data)
    {
        // The home page first (other pages go under it); its own content last, because it refers to recipes
        var homeData = data["home"]!.AsObject();
        var home = _contentService.GetRootContent().FirstOrDefault(item => item.ContentType.Alias == "HomePage");
        var newHome = home is null;
        if (newHome)
        {
            home = await CreateAsync("HomePage", null, new JsonObject { ["name"] = homeData["name"]!.DeepClone() });
        }

        if (home is null)
        {
            return;
        }

        var sections = new Dictionary<string, IContent>();
        foreach (var child in Children(home.Id))
        {
            sections.TryAdd(child.ContentType.Alias, child);
        }

        UploadMedia(data);
        foreach (var section in data["sections"]!.AsArray().Select(item => item!.AsObject()))
        {
            var alias = (string)section["type"]!;
            if (!sections.ContainsKey(alias) && await CreateAsync(alias, home.Key, section) is { } created)
            {
                sections[alias] = created;
            }
        }

        foreach (var group in data["children"]!.AsArray().Select(item => item!.AsObject()))
        {
            var alias = (string)group["type"]!;
            if (!sections.TryGetValue((string)group["parent"]!, out var parent))
            {
                continue;
            }

            var existing = Children(parent.Id).Where(child => child.ContentType.Alias == alias).ToList();
            foreach (var item in group["items"]!.AsArray().Select(item => item!.AsObject()))
            {
                // Matched by name: categories and recipes that are already there are only remembered as references
                var name = (string)item["name"]!;
                var document = existing.FirstOrDefault(child => child.Name == name)
                               ?? (existing.Count == 0 ? await CreateAsync(alias, parent.Key, item) : null);
                if (document is not null)
                {
                    _refs[RefName(alias, item)] = document.Key;
                }
            }
        }

        if (newHome)
        {
            await UpdateAsync(home, homeData["values"]!.AsObject());
        }
    }

    private static string RefName(string alias, JsonObject item)
        => alias == "CategoryPage" ? "category:" + (string)item["name"]! : "recipe:" + (string?)item["urlName"];

    // ── Documents ───────────────────────────────────────────────────────────

    private async Task<IContent?> CreateAsync(string alias, Guid? parentKey, JsonObject item)
    {
        var contentType = _contentTypeService.Get(alias) ?? throw new InvalidOperationException($"Unknown document type '{alias}'.");
        var values = item["values"]?.AsObject() ?? new JsonObject();
        if (item["urlName"] is { } urlName)
        {
            values["umbracoUrlName"] = urlName.DeepClone();
        }

        var key = Guid.NewGuid();
        var model = new ContentCreateModel
        {
            Key = key,
            ContentTypeKey = contentType.Key,
            ParentKey = parentKey,
            TemplateKey = (await _templateService.GetAsync(alias))?.Key,
            Variants = [new VariantModel { Culture = null, Name = (string)item["name"]! }],
            Properties = values.Select(entry => Property(contentType, entry.Key, entry.Value!)).ToList(),
        };
        var result = await _contentEditingService.CreateAndPublishAsync(model, Invariant, UserKey);
        Log(result.Success, result.Status, $"{alias} \"{item["name"]}\"");
        return result.Success ? _contentService.GetById(key) : null;
    }

    private async Task UpdateAsync(IContent content, JsonObject values)
    {
        var contentType = _contentTypeService.Get(content.ContentType.Key)!;
        var model = new ContentUpdateModel
        {
            TemplateKey = content.TemplateId is { } templateId ? (await _templateService.GetAsync(templateId))?.Key : null,
            Variants = [new VariantModel { Culture = null, Name = content.Name! }],
            Properties = values.Select(entry => Property(contentType, entry.Key, entry.Value!)).ToList(),
        };
        var result = await _contentEditingService.UpdateAndPublishAsync(content.Key, model, Invariant, UserKey);
        Log(result.Success, result.Status, $"{content.ContentType.Alias} \"{content.Name}\"");
    }

    private List<IContent> Children(int parentId)
        => _contentService.GetPagedChildren(parentId, 0, 500, out _, propertyAliases: null, filter: null, ordering: null, loadTemplates: true).ToList();

    // ── Media ───────────────────────────────────────────────────────────────

    /// <summary>Uploads every image the content refers to (media:file.jpg) into the media folder "Broudo's Kitchen", once.</summary>
    private void UploadMedia(JsonObject data)
    {
        var files = Strings(data).Where(value => value.StartsWith("media:")).Select(value => value[6..]).Distinct().ToList();
        if (files.Count == 0)
        {
            return;
        }

        var folder = _mediaService.GetRootMedia().FirstOrDefault(item => item.Name == "Broudo's Kitchen" && item.ContentType.Alias == Constants.Conventions.MediaTypes.Folder);
        if (folder is null)
        {
            folder = _mediaService.CreateMedia("Broudo's Kitchen", Constants.System.Root, Constants.Conventions.MediaTypes.Folder);
            _mediaService.Save(folder);
        }

        var existing = _mediaService.GetPagedChildren(folder.Id, 0, 1000, out _).ToList();
        foreach (var fileName in files)
        {
            var name = Path.GetFileNameWithoutExtension(fileName);
            var media = existing.FirstOrDefault(item => item.Name == name) ?? Upload(folder, fileName);
            if (media is not null)
            {
                _refs["media:" + fileName] = media.Key;
            }
        }
    }

    private IMedia? Upload(IMedia folder, string fileName)
    {
        var file = Path.Combine(_environment.ContentRootPath, MediaFolder, fileName);
        if (!File.Exists(file))
        {
            _logger.LogWarning("Default content: image {File} not found.", file);
            return null;
        }

        var media = _mediaService.CreateMedia(Path.GetFileNameWithoutExtension(fileName), folder, Constants.Conventions.MediaTypes.Image);
        using (var stream = File.OpenRead(file))
        {
            media.SetValue(_mediaFileManager, _mediaUrlGenerators, _shortStringHelper, _contentTypeBaseServiceProvider,
                Constants.Conventions.Media.File, fileName, stream);
        }

        _mediaService.Save(media);
        return media;
    }

    private static IEnumerable<string> Strings(JsonNode? node) => node switch
    {
        JsonObject obj => obj.SelectMany(entry => Strings(entry.Value)),
        JsonArray array => array.SelectMany(Strings),
        JsonValue value when value.GetValueKind() == JsonValueKind.String => [(string)value!],
        _ => [],
    };

    // ── Values in the backoffice (editor) format ──────────────────────────────

    private PropertyValueModel Property(IContentTypeComposition contentType, string alias, JsonNode value)
    {
        var propertyType = PropertyType(contentType, alias);
        var editorValue = EditorValue(propertyType, value);
        return new PropertyValueModel
        {
            Alias = alias,
            Culture = null,
            // Choice editors read a list of strings, text and date editors a string; the others read the JSON as the backoffice sends it
            Value = editorValue switch
            {
                JsonArray list when propertyType.PropertyEditorAlias is Constants.PropertyEditors.Aliases.DropDownListFlexible or Constants.PropertyEditors.Aliases.Tags
                    => list.Select(item => (string)item!).ToArray(),
                // The document picker ignores anything but a JsonArray (it would save nothing)
                JsonArray references when propertyType.PropertyEditorAlias is Constants.PropertyEditors.Aliases.MultiNodeTreePicker
                    => references,
                JsonValue text when text.GetValueKind() == JsonValueKind.String => (string)text!,
                JsonValue flag when flag.GetValueKind() is JsonValueKind.True or JsonValueKind.False => (bool)flag,
                _ => JsonSerializer.SerializeToElement(editorValue),
            },
        };
    }

    private static IPropertyType PropertyType(IContentTypeComposition contentType, string alias)
        => contentType.CompositionPropertyTypes.FirstOrDefault(property => property.Alias == alias)
           ?? throw new InvalidOperationException($"{contentType.Alias} has no property '{alias}'.");

    private JsonNode? EditorValue(IPropertyType propertyType, JsonNode value) => propertyType.PropertyEditorAlias switch
    {
        Constants.PropertyEditors.Aliases.BlockList => BlockList(value.AsArray()),
        Constants.PropertyEditors.Aliases.DropDownListFlexible => value is JsonArray ? value.DeepClone() : new JsonArray((string)value!),
        Constants.PropertyEditors.Aliases.MultiNodeTreePicker => new JsonArray(Values(value)
            .Where(_refs.ContainsKey)
            .Select(reference => (JsonNode)new JsonObject { ["type"] = "document", ["unique"] = _refs[reference] }).ToArray()),
        Constants.PropertyEditors.Aliases.MediaPicker3 => new JsonArray(Values(value)
            .Where(_refs.ContainsKey)
            .Select(reference => (JsonNode)new JsonObject
            {
                ["key"] = Guid.NewGuid(),
                ["mediaKey"] = _refs[reference],
                ["mediaTypeAlias"] = Constants.Conventions.MediaTypes.Image,
                ["crops"] = new JsonArray(),
                ["focalPoint"] = null,
            }).ToArray()),
        Constants.PropertyEditors.Aliases.RichText => new JsonObject { ["markup"] = (string)value!, ["blocks"] = null },
        Constants.PropertyEditors.Aliases.DateTime => JsonValue.Create(DateTime.Parse((string)value!).ToString("yyyy-MM-dd HH:mm:ss")),
        _ => value.DeepClone(),
    };

    private JsonObject BlockList(JsonArray blocks)
    {
        var layout = new JsonArray();
        var contentData = new JsonArray();
        var expose = new JsonArray();
        foreach (var block in blocks.Select(block => block!.AsObject()))
        {
            var elementType = _contentTypeService.Get((string)block["type"]!)
                              ?? throw new InvalidOperationException($"Unknown block type '{block["type"]}'.");
            var key = Guid.NewGuid();
            var values = new JsonArray();
            foreach (var (alias, value) in block.Where(entry => entry.Key != "type"))
            {
                var propertyType = PropertyType(elementType, alias);
                values.Add(new JsonObject
                {
                    ["alias"] = alias,
                    ["culture"] = null,
                    ["segment"] = null,
                    ["editorAlias"] = propertyType.PropertyEditorAlias,
                    ["value"] = EditorValue(propertyType, value!),
                });
            }

            contentData.Add(new JsonObject { ["key"] = key, ["contentTypeKey"] = elementType.Key, ["values"] = values });
            layout.Add(new JsonObject { ["contentKey"] = key });
            expose.Add(new JsonObject { ["contentKey"] = key, ["culture"] = null, ["segment"] = null });
        }

        return new JsonObject
        {
            ["layout"] = new JsonObject { [Constants.PropertyEditors.Aliases.BlockList] = layout },
            ["contentData"] = contentData,
            ["settingsData"] = new JsonArray(),
            ["expose"] = expose,
        };
    }

    private static IEnumerable<string> Values(JsonNode value) => value is JsonArray array ? array.Select(item => (string)item!) : [(string)value!];

    private void Log(bool success, object status, string what)
    {
        if (success)
        {
            _logger.LogInformation("Default content: created {What}.", what);
        }
        else
        {
            _logger.LogError("Default content: could not save {What}: {Status}.", what, status);
        }
    }
}

public class ContentSeederComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, ContentSeeder>();
}
