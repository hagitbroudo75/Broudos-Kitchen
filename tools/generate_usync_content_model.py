"""Generates the uSync files of the Broudo's Kitchen content model (document types, element types, data types, templates).

After running it: start the site (uSync imports the settings at startup), then run uSync "Export" in the
backoffice so the files are rewritten in uSync's own format; otherwise uSync keeps reporting them as changed.
"""
import json
import uuid
import xml.etree.ElementTree as ET
from pathlib import Path



ROOT = Path(__file__).resolve().parents[1]
SYNC_ROOT = ROOT / "uSync" / "v18"
CONTENT_TYPES = SYNC_ROOT / "ContentTypes"
DATA_TYPES = SYNC_ROOT / "DataTypes"
TEMPLATES = SYNC_ROOT / "Templates"
NAMESPACE = uuid.UUID("8e7d2a51-4c3b-4f0e-a6d9-1b5c7e93f204")
PREFIX = "Kitchen"


def key_for(alias):
    return str(uuid.uuid5(NAMESPACE, alias))


def safe_file(value):
    return "".join(c if c.isalnum() or c in "-_" else "-" for c in value)


def load_data_types():
    result = {}
    for path in DATA_TYPES.glob("*.config"):
        root = ET.parse(path).getroot()
        info = root.find("Info")
        result.setdefault(info.findtext("EditorAlias"), {
            "key": root.attrib["Key"],
            "ui": info.findtext("EditorUIAlias"),
        })
    return result


DATA_TYPES_BY_EDITOR = load_data_types()


def field(alias, name, editor, tab="content", options=None):
    return {"alias": alias, "name": name, "editor": editor, "tab": tab, "options": options}


def text(alias, name, tab="content"):
    return field(alias, name, "text", tab)


def area(alias, name, tab="content"):
    return field(alias, name, "textarea", tab)


def number(alias, name, tab="content"):
    return field(alias, name, "number", tab)


def decimal(alias, name, tab="content", step="0.5"):
    # step: the smallest change the backoffice accepts (0.5 for bathrooms, 0.01 for two decimal places)
    return field(alias, name, "decimal", tab, step)


def image(alias, name, tab="content"):
    return field(alias, name, "image", tab)


def url(alias, name, tab="content"):
    return field(alias, name, "url", tab)


def date(alias, name, tab="content"):
    return field(alias, name, "date", tab)


def boolean(alias, name, tab="content"):
    return field(alias, name, "boolean", tab)


def dropdown(alias, name, options, tab="content"):
    return field(alias, name, "dropdown", tab, options)


def blocks(alias, name, allowed, tab="content"):
    return field(alias, name, "blockList", tab, allowed)


def tags(alias, name, tab="content"):
    return field(alias, name, "tags", tab)


def picker(alias, name, document_type, tab="content"):
    # Several documents of one type (e.g. the recipe's categories)
    return field(alias, name, "picker", tab, document_type)


# Labels are in Hebrew: the site is managed by Galit, in Hebrew.
BLOCKS = {
    "IngredientGroupBlock": {"name": "קבוצת חומרים", "label": "{=groupName}", "fields": [
        text("groupName", "שם הקבוצה (למשל: לבצק). ריק = בלי כותרת"),
        blocks("items", "חומרים", ["IngredientBlock"]),
    ]},
    "IngredientBlock": {"name": "חומר", "label": "{=name}", "fields": [
        text("name", "חומר"),
        decimal("quantity", "כמות (מספר, משתנה בהתאמת כמויות)", step="0.01"),
        text("quantityText", "כמות כטקסט (למשל: לפי הטעם, לא משתנה)"),
        text("unit", "יחידה (למשל: גרם, כפות)"),
        text("note", "הערה (למשל: לא חובה)"),
    ]},
    "StepBlock": {"name": "שלב", "label": "{=text}", "fields": [
        area("text", "השלב"),
    ]},
}

URL_NAME = text("umbracoUrlName", "כתובת העמוד באנגלית (למשל: challah). ריק = לפי השם", "settings")
LIST_INTRO = [text("eyebrow", "כותרת עליונה קטנה"), area("intro", "טקסט פתיחה")]

DIFFICULTIES = ["קלה", "בינונית", "מאתגרת"]
KASHRUT = ["בשרי", "חלבי", "פרווה"]
VISIBILITY = ["רק אני", "המאגר המשפחתי"]
STATUSES = ["טיוטה", "ממתין לאישור", "פורסם", "נדחה", "בארכיון"]

DOCUMENTS = {
    "HomePage": {"name": "עמוד הבית", "root": True, "icon": "icon-home", "fields": [
        image("heroImage", "תמונת המטבח", "hero"),
        text("heroImageAlt", "תיאור התמונה (לקוראי מסך)", "hero"),
        text("searchPlaceholder", "הטקסט בשורת החיפוש", "hero"),
        area("popularSearches", "חיפושים פופולריים (אחד בכל שורה, למשל #שבת)", "hero"),
        area("introText", "טקסט ההיכרות", "intro"),
        text("recipesButtonTitle", "כפתור ימני: כותרת", "buttons"),
        text("recipesButtonText", "כפתור ימני: טקסט", "buttons"),
        text("linksButtonTitle", "כפתור אמצעי: כותרת", "buttons"),
        text("linksButtonText", "כפתור אמצעי: טקסט", "buttons"),
        text("addButtonTitle", "כפתור שמאלי: כותרת", "buttons"),
        text("addButtonText", "כפתור שמאלי: טקסט", "buttons"),
        text("featuredEyebrow", "כותרת עליונה קטנה", "featured"),
        text("featuredTitle", "כותרת", "featured"),
        picker("featuredRecipes", "המתכונים הנבחרים (לפי הסדר)", "RecipePage", "featured"),
    ]},
    "AboutPage": {"name": "אודות", "icon": "icon-user", "fields": [
        text("eyebrow", "כותרת עליונה קטנה"),
        area("lead", "פסקת פתיחה"),
        field("body", "הטקסט המלא", "richtext"),
        area("closingText", "טקסט הסיום"),
        text("signature", "חתימה"),
        URL_NAME,
    ]},
    "RecipesPage": {"name": "כל המתכונים", "icon": "icon-book-alt", "fields": [text("eyebrow", "כותרת עליונה קטנה"), URL_NAME]},
    "RecipePage": {"name": "מתכון", "icon": "icon-food", "fields": [
        text("ownerName", "מתכון של (למשל: סבתא עתליה)"),
        text("creditText", "קרדיט (למשל: בהשראת מתכון של...)"),
        text("creditUrl", "קישור לקרדיט"),
        picker("categories", "קטגוריות", "CategoryPage"),
        tags("tags", "תגיות (בלי #)"),
        image("mainImage", "תמונה ראשית"),
        text("mainImageAlt", "תיאור התמונה (ריק = שם המתכון)"),
        field("gallery", "תמונות נוספות", "multiImage"),
        decimal("yieldQuantity", "כמות: מספר (למשל 2)", "facts", step="0.01"),
        text("yieldText", "כמות: טקסט (למשל: חלות גדולות)", "facts"),
        text("totalTime", "זמן כולל (למשל: 4–5 שעות)", "facts"),
        dropdown("difficulty", "רמת קושי", DIFFICULTIES, "facts"),
        dropdown("kashrut", "כשרות", KASHRUT, "facts"),
        blocks("ingredientGroups", "קבוצות חומרים", ["IngredientGroupBlock"], "ingredients"),
        area("scaleNote", "הערה כשמשנים כמויות (למשל: זמני האפייה לא השתנו)", "ingredients"),
        blocks("steps", "שלבי ההכנה", ["StepBlock"], "method"),
        area("ownerNotes", "הערות של בעל המתכון (אחת בכל שורה)", "method"),
        area("tip", "טיפ", "method"),
        dropdown("visibility", "מי רואה את המתכון (יופעל בשלב ב׳)", VISIBILITY, "settings"),
        dropdown("status", "סטטוס", STATUSES, "settings"),
        date("publishedDate", "תאריך פרסום", "settings"),
        date("contentUpdatedDate", "תאריך עדכון", "settings"),
        URL_NAME,
    ]},
    "CategoriesPage": {"name": "קטגוריות", "icon": "icon-tags", "fields": [text("eyebrow", "כותרת עליונה קטנה"), URL_NAME]},
    "CategoryPage": {"name": "קטגוריה", "icon": "icon-tag", "template": False, "fields": [
        image("image", "תמונה (ריק = תמונה של מתכון מהקטגוריה)"),
    ]},
    "FoundOnlinePage": {"name": "מצאנו ברשת ואהבנו", "icon": "icon-link", "fields": LIST_INTRO + [URL_NAME]},
    "FoundOnlineItem": {"name": "המלצה מהרשת", "icon": "icon-link", "template": False, "fields": [
        text("sourceName", "שם היוצר או האתר"),
        text("url", "קישור למתכון המקורי"),
        picker("categories", "קטגוריות", "CategoryPage"),
        area("note", "הערה אישית"),
        text("addedBy", "נוסף על ידי"),
        date("addedDate", "תאריך הוספה"),
    ]},
    "MyRecipeBookPage": {"name": "ספר המתכונים שלי", "icon": "icon-bookmark", "fields": [text("eyebrow", "כותרת עליונה קטנה"), URL_NAME]},
    "AddRecipePage": {"name": "הוספת מתכון", "icon": "icon-add", "fields": LIST_INTRO + [URL_NAME]},
}

PARENTAGE = {
    "HomePage": ["AboutPage", "RecipesPage", "CategoriesPage", "FoundOnlinePage", "MyRecipeBookPage", "AddRecipePage"],
    "RecipesPage": ["RecipePage"],
    "CategoriesPage": ["CategoryPage"],
    "FoundOnlinePage": ["FoundOnlineItem"],
}

TAB_NAMES = {"content": "תוכן", "hero": "תמונה וחיפוש", "intro": "טקסט היכרות", "buttons": "כפתורים", "featured": "מתכונים נבחרים",
             "facts": "נתונים", "ingredients": "חומרים", "method": "אופן ההכנה", "settings": "הגדרות"}


EDITOR_MAP = {
    "text": "Umbraco.TextBox",
    "textarea": "Umbraco.TextArea",
    "number": "Umbraco.Integer",
    "decimal": "Umbraco.Decimal",
    "boolean": "Umbraco.TrueFalse",
    "richtext": "Umbraco.RichText",
    "image": "Umbraco.MediaPicker3",
    "multiImage": "Umbraco.MediaPicker3",
    "url": "Umbraco.MultiUrlPicker",
    "date": "Umbraco.DateTime",
    "contentPicker": "Umbraco.ContentPicker",
    "contentPickerMultiple": "Umbraco.MultiNodeTreePicker",
    "dropdown": "Umbraco.DropDown.Flexible",
    "blockList": "Umbraco.BlockList",
    "tags": "Umbraco.Tags",
    "picker": "Umbraco.MultiNodeTreePicker",
}


def create_data_type(name, editor_alias, ui_alias, config):
    key = key_for("datatype:" + name)
    root = ET.Element("DataType", {"Key": key, "Alias": name, "Level": "1"})
    info = ET.SubElement(root, "Info")
    ET.SubElement(info, "Name").text = name
    ET.SubElement(info, "EditorAlias").text = editor_alias
    ET.SubElement(info, "EditorUIAlias").text = ui_alias
    ET.SubElement(root, "Config").text = json.dumps(config, ensure_ascii=False, separators=(",", ":"))
    write_xml(root, DATA_TYPES / (safe_file(name) + ".config"))
    return key


def write_xml(root, path):
    # uSync names its own exports differently (e.g. lower case); drop any file that holds the same item
    key = root.attrib.get("Key")
    for existing in path.parent.glob("*.config") if path.parent.exists() else []:
        if existing.name != path.name and key and f'Key="{key}"' in existing.read_text(encoding="utf-8-sig")[:400]:
            existing.unlink()
    ET.indent(root, space="  ")
    xml = ET.tostring(root, encoding="unicode", xml_declaration=False)
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text('<?xml version="1.0" encoding="utf-8"?>\n' + xml + "\n", encoding="utf-8")


def ensure_data_types():
    def configure_field(owner, item):
        editor = item["editor"]
        editor_alias = EDITOR_MAP[editor]
        name = f"{PREFIX} - {owner} - {item['alias']}"
        if editor == "dropdown":
            item["dataTypeKey"] = create_data_type(name, editor_alias, "Umb.PropertyEditorUi.Dropdown", {"items": item["options"], "multiple": False})
        elif editor == "decimal":
            step = item["options"] or "0.5"
            type_name = f"{PREFIX} - Decimal" if step == "0.5" else f"{PREFIX} - Decimal ({step})"
            item["dataTypeKey"] = create_data_type(type_name, editor_alias, "Umb.PropertyEditorUi.Decimal", {"step": step})
        elif editor == "date":
            item["dataTypeKey"] = ET.parse(DATA_TYPES / "DatePicker.config").getroot().attrib["Key"]
        elif editor == "contentPicker":
            item["dataTypeKey"] = DATA_TYPES_BY_EDITOR[editor_alias]["key"]
        elif editor == "contentPickerMultiple":
            item["dataTypeKey"] = create_data_type(name, editor_alias, "Umb.PropertyEditorUi.MultiDocumentPicker", {"minNumber": 0, "maxNumber": 0})
        elif editor == "picker":
            item["dataTypeKey"] = create_data_type(f"{PREFIX} - {item['options']} picker", editor_alias, "Umb.PropertyEditorUi.ContentPicker", {
                "minNumber": 0, "maxNumber": 0, "startNode": {"type": "content"}, "filter": key_for("contenttype:" + item["options"]), "showOpenButton": False, "ignoreUserStartNodes": False})
        elif editor == "multiImage":
            item["dataTypeKey"] = create_data_type(name, editor_alias, "Umb.PropertyEditorUi.MediaPicker", {"multiple": True, "validationLimit": {"min": 0}})
        elif editor == "blockList":
            item["dataTypeKey"] = create_data_type(name, editor_alias, "Umb.PropertyEditorUi.BlockList", {
                "blocks": [{"contentElementTypeKey": key_for("contenttype:" + block), "label": BLOCKS[block]["label"], "editorSize": "medium", "forceHideContentEditorInOverlay": False} for block in item["options"]],
                "validationLimit": {},
                "useSingleBlockMode": False,
                "useLiveEditing": False,
                "useInlineEditingAsDefault": False,
            })

    for alias, spec in BLOCKS.items():
        for item in spec["fields"]:
            configure_field(alias, item)
    for alias, document in DOCUMENTS.items():
        for item in document.get("fields", []):
            configure_field(alias, item)


def datatype_key(item):
    if "dataTypeKey" in item:
        return item["dataTypeKey"]
    if item["editor"] == "image":
        return ET.parse(DATA_TYPES / "MediaPicker.config").getroot().attrib["Key"]
    return DATA_TYPES_BY_EDITOR[EDITOR_MAP[item["editor"]]]["key"]


def build_content_type(alias, spec, element=False):
    key = key_for("contenttype:" + alias)
    root = ET.Element("ContentType", {"Key": key, "Alias": alias, "Level": "1"})
    info = ET.SubElement(root, "Info")
    ET.SubElement(info, "Name").text = spec["name"]
    ET.SubElement(info, "Icon").text = spec.get("icon", "icon-box" if element else "icon-document")
    ET.SubElement(info, "Thumbnail").text = ""
    ET.SubElement(info, "Description").text = ""
    ET.SubElement(info, "AllowAtRoot").text = str(spec.get("root", False)).lower()
    ET.SubElement(info, "ListView").text = "00000000-0000-0000-0000-000000000000"
    ET.SubElement(info, "Variations").text = "Nothing"
    ET.SubElement(info, "IsElement").text = str(element).lower()
    if spec.get("compositions"):
        compositions = ET.SubElement(info, "Compositions")
        for composition in spec["compositions"]:
            ET.SubElement(compositions, "Composition", {"Key": key_for("contenttype:" + composition)}).text = composition
    template = alias if spec.get("template") else ""
    ET.SubElement(info, "DefaultTemplate").text = template
    allowed_templates = ET.SubElement(info, "AllowedTemplates")
    if template:
        ET.SubElement(allowed_templates, "Template", {"Key": key_for("template:" + alias)}).text = alias

    groups = {}
    for item in spec.get("fields", []):
        groups.setdefault(item["tab"], []).append(item)

    tabs = ET.SubElement(root, "Tabs")
    tab_names = TAB_NAMES
    for sort, tab_alias in enumerate(groups, start=1):
        tab = ET.SubElement(tabs, "Tab")
        ET.SubElement(tab, "Key").text = key_for(f"tab:{alias}:{tab_alias}")
        ET.SubElement(tab, "Caption").text = tab_names.get(tab_alias, tab_alias)
        ET.SubElement(tab, "Alias").text = tab_alias
        ET.SubElement(tab, "Type").text = "Tab"
        ET.SubElement(tab, "SortOrder").text = str(sort)

    generic = ET.SubElement(root, "GenericProperties")
    sort_order = 0
    for tab_alias, tab_fields in groups.items():
        for item in tab_fields:
            sort_order += 1
            prop = ET.SubElement(generic, "GenericProperty")
            ET.SubElement(prop, "Key").text = key_for(f"property:{alias}:{item['alias']}")
            ET.SubElement(prop, "Name").text = item["name"]
            ET.SubElement(prop, "Alias").text = item["alias"]
            ET.SubElement(prop, "Definition").text = datatype_key(item)
            ET.SubElement(prop, "Type").text = EDITOR_MAP[item["editor"]]
            ET.SubElement(prop, "Mandatory").text = "false"
            ET.SubElement(prop, "Validation").text = ""
            ET.SubElement(prop, "Description").text = ""
            ET.SubElement(prop, "SortOrder").text = str(sort_order)
            ET.SubElement(prop, "Tab", {"Alias": tab_alias}).text = tab_names.get(tab_alias, tab_alias)
            ET.SubElement(prop, "MandatoryMessage").text = ""
            ET.SubElement(prop, "ValidationRegExpMessage").text = ""
            ET.SubElement(prop, "LabelOnTop").text = "false"
            ET.SubElement(prop, "Variations").text = "Nothing"

    structure = ET.SubElement(root, "Structure")
    for index, child in enumerate(PARENTAGE.get(alias, [])):
        ET.SubElement(structure, "ContentType", {"Key": key_for("contenttype:" + child), "SortOrder": str(index)}).text = child

    write_xml(root, CONTENT_TYPES / (alias + ".config"))


def build_template(alias):
    root = ET.Element("Template", {"Key": key_for("template:" + alias), "Alias": alias, "Level": "1"})
    ET.SubElement(root, "Name").text = alias
    ET.SubElement(root, "Parent")
    write_xml(root, TEMPLATES / (alias + ".config"))


def main():
    ensure_data_types()
    for alias, spec in DOCUMENTS.items():
        if not spec.get("composition") and spec.get("template", True):
            spec["template"] = True
            build_template(alias)
    for alias, spec in BLOCKS.items():
        build_content_type(alias, {"name": spec["name"], "fields": spec["fields"]}, element=True)
    for alias, spec in DOCUMENTS.items():
        build_content_type(alias, spec)

    print(f"Generated {len(BLOCKS) + len(DOCUMENTS)} content types in {CONTENT_TYPES}")


if __name__ == "__main__":
    main()
