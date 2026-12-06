"""Export the VoxSelect Store listing JSON into copy-paste files and a workbook."""
from __future__ import annotations

import csv
import json
import sys
from pathlib import Path

from openpyxl import Workbook
from openpyxl.styles import Alignment, Font, PatternFill
from openpyxl.utils import get_column_letter

ROOT = Path(__file__).resolve().parent
LISTING = ROOT / "listing"
LOCALES = ["en-US", "zh-CN", "zh-TW", "ja-JP", "de-DE", "es-ES", "fr-FR", "pl-PL", "cs-CZ", "ar-SA"]
FIELDS = [
    ("productName", "00-product-name.txt"),
    ("description", "01-description.txt"),
    ("shortDescription", "02-short-description.txt"),
    ("releaseNotes", "04-release-notes.txt"),
    ("copyright", "06-copyright.txt"),
    ("licenseTerms", "07-license-terms.txt"),
    ("developer", "08-developer.txt"),
    ("shortTitle", "09-short-title.txt"),
    ("voiceTitle", "10-voice-title.txt"),
]

LIMITS = {
    "description": 10000,
    "shortDescription": 1000,
    "releaseNotes": 1500,
    "copyright": 200,
    "licenseTerms": 10000,
    "developer": 255,
    "shortTitle": 50,
    "voiceTitle": 255,
}


def fail(message: str) -> None:
    print("ERROR:", message)
    sys.exit(1)


def load(locale: str) -> dict:
    path = LISTING / f"{locale}.json"
    if not path.exists():
        fail(f"missing {path}")
    data = json.loads(path.read_text(encoding="utf-8"))
    if data.get("locale") != locale:
        fail(f"{locale}: locale field is {data.get('locale')}")
    return data


def validate(locale: str, data: dict) -> None:
    for key, limit in LIMITS.items():
        value = data.get(key, "")
        if not isinstance(value, str):
            fail(f"{locale}: {key} is not a string")
        if len(value) > limit:
            fail(f"{locale}: {key} is {len(value)} chars; limit {limit}")
    features = data.get("features", [])
    if len(features) != 8:
        fail(f"{locale}: expected 8 features, got {len(features)}")
    if any(len(item) > 200 for item in features):
        fail(f"{locale}: a feature exceeds 200 chars")
    keywords = data.get("keywords", [])
    if len(keywords) != 7:
        fail(f"{locale}: expected 7 keywords, got {len(keywords)}")
    if any(len(item) > 40 for item in keywords):
        fail(f"{locale}: a keyword exceeds 40 chars")
    if len(" ".join(keywords).split()) > 21:
        fail(f"{locale}: keywords exceed 21 words")


def main() -> None:
    all_rows = []
    for locale in LOCALES:
        data = load(locale)
        validate(locale, data)
        folder = LISTING / locale
        folder.mkdir(parents=True, exist_ok=True)
        for key, name in FIELDS:
            (folder / name).write_text(data.get(key, ""), encoding="utf-8")
        (folder / "03-features.txt").write_text("\n".join(data["features"]) + "\n", encoding="utf-8")
        (folder / "05-keywords.txt").write_text("\n".join(data["keywords"]) + "\n", encoding="utf-8")
        (folder / "listing.json").write_text(
            json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
        )
        all_rows.append(data)
        print(f"{locale}: {len(data['description'])} chars, {len(data['features'])} features, 7 keywords")

    csv_path = ROOT / "listing-all.csv"
    with csv_path.open("w", encoding="utf-8-sig", newline="") as handle:
        writer = csv.writer(handle)
        writer.writerow(
            ["locale", "languageName", "productName", "shortTitle", "voiceTitle", "shortDescription",
             "description", "releaseNotes", "copyright", "licenseTerms", "developer", "keywords"]
            + [f"feature{i}" for i in range(1, 9)]
        )
        for data in all_rows:
            writer.writerow(
                [data.get("locale"), data.get("languageName"), data.get("productName"),
                 data.get("shortTitle"), data.get("voiceTitle"), data.get("shortDescription"),
                 data.get("description"), data.get("releaseNotes"), data.get("copyright"),
                 data.get("licenseTerms"), data.get("developer"), " | ".join(data["keywords"])]
                + data["features"]
            )

    workbook = Workbook()
    sheet = workbook.active
    sheet.title = "Store listing"
    headers = ["Language", "Code", "Product name", "Short title", "Short description",
               "Description", "Feature 1", "Feature 2", "Feature 3", "Feature 4",
               "Feature 5", "Feature 6", "Feature 7", "Feature 8", "Keywords",
               "What's new", "Copyright", "License terms", "Developer"]
    sheet.append(headers)
    for cell in sheet[1]:
        cell.font = Font(bold=True, color="FFFFFF")
        cell.fill = PatternFill("solid", fgColor="0078D4")
        cell.alignment = Alignment(wrap_text=True, vertical="center")
    for data in all_rows:
        sheet.append(
            [data["languageName"], data["locale"], data["productName"], data["shortTitle"],
             data["shortDescription"], data["description"]]
            + data["features"]
            + [" | ".join(data["keywords"]), data["releaseNotes"], data["copyright"],
               data["licenseTerms"], data["developer"]]
        )
    widths = [16, 10, 14, 14, 55, 90, 38, 38, 38, 38, 38, 38, 38, 38, 45, 55, 45, 45, 18]
    for index, width in enumerate(widths, 1):
        sheet.column_dimensions[get_column_letter(index)].width = width
    sheet.freeze_panes = "C2"
    for row in sheet.iter_rows(min_row=2):
        for cell in row:
            cell.alignment = Alignment(wrap_text=True, vertical="top")

    guide = workbook.create_sheet("How to fill")
    guide.column_dimensions["A"].width = 30
    guide.column_dimensions["B"].width = 85
    guide.append(["Field", "Instructions"])
    for cell in guide[1]:
        cell.font = Font(bold=True, color="FFFFFF")
        cell.fill = PatternFill("solid", fgColor="0078D4")
    guide_rows = [
        ("Product name", "VoxSelect in every language; do not translate the brand."),
        ("Description", "Required, max 10,000. Paste 01-description.txt."),
        ("What's new", "Max 1,500. First submission can be blank; later use 04-release-notes.txt."),
        ("Product features", "Up to 20, each max 200. Paste each line of 03-features.txt into a separate field."),
        ("Screenshots", "At least 1, 4 recommended, 1366x768 or larger. Use store/images/<code>/01..04."),
        ("Store logos", "Use store/images/common/poster-1440x2160.png and app-tile-300/150/71."),
        ("16:9 hero", "Use store/images/common/hero-3840x2160.png; it intentionally has no product name."),
        ("Short title", "Max 50; VoxSelect."),
        ("Voice title", "Max 255; optional."),
        ("Short description", "Max 1,000; paste 02-short-description.txt."),
        ("Keywords", "Up to 7, each max 40 chars, max 21 words total. One keyword per field."),
        ("Copyright", "Max 200; paste 06-copyright.txt."),
        ("Additional license terms", "Max 10,000; paste 07-license-terms.txt."),
        ("Developer", "Max 255; paste 08-developer.txt."),
        ("Screenshots order", "01-general, 02-reading, 03-shortcuts, 04-credits."),
        ("Languages", "Repeat for en-US, zh-CN, zh-TW, ja-JP, de-DE, es-ES, fr-FR, pl-PL, cs-CZ, ar-SA."),
    ]
    for row in guide_rows:
        guide.append(row)

    out = ROOT / "VoxSelect-Store-Listing.xlsx"
    workbook.save(out)
    print("wrote", out)
    print("wrote", csv_path)


if __name__ == "__main__":
    main()
