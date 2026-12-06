# VoxSelect Microsoft Store listing kit

This folder contains the text and images for **Partner Center → Store listing**.
It covers all ten UI languages that VoxSelect ships:

| Partner Center language | Code | Folder |
|---|---|---|
| English (United States) | `en-US` | `listing/en-US/` |
| Chinese (Simplified) | `zh-CN` | `listing/zh-CN/` |
| Chinese (Traditional) | `zh-TW` | `listing/zh-TW/` |
| Japanese | `ja-JP` | `listing/ja-JP/` |
| German | `de-DE` | `listing/de-DE/` |
| Spanish | `es-ES` | `listing/es-ES/` |
| French | `fr-FR` | `listing/fr-FR/` |
| Polish | `pl-PL` | `listing/pl-PL/` |
| Czech | `cs-CZ` | `listing/cs-CZ/` |
| Arabic | `ar-SA` | `listing/ar-SA/` |

The source JSON is in `store/listing/<code>.json`; the generated copy-paste
files are in `store/listing/<code>/`. Rebuild them after editing JSON with:

```powershell
python .\store\export-listing.py
```

## What to fill on the page

The saved Partner Center page is the **Store listing** task. The labels and
limits are:

| Field on the page | Limit / requirement | Source file |
|---|---|---|
| 产品名称 / Product name | Reserved product name; does not change per language | `00-product-name.txt` |
| 说明 / Description | **Required**, max 10,000 characters | `01-description.txt` |
| 此版本的新增功能 / What's new | Max 1,500; first submission may be left blank | `04-release-notes.txt` |
| 产品功能 / Product features | Up to 20, each max 200 | `03-features.txt` |
| 屏幕截图 / Screenshots | At least 1; 4 recommended; 1366×768 or larger | `store/images/<code>/` |
| Microsoft Store 徽标 / logos | 9:16 poster, 1:1 cool image, 1:1 tile icons | `store/images/common/` |
| 16:9 超级英雄画 / hero | 1920×1080 or 3840×2160 | `store/images/common/hero-3840x2160.png` |
| 短标题 / Short title | Max 50 | `09-short-title.txt` |
| 语音标题 / Voice title | Max 255; optional | `10-voice-title.txt` |
| 简短描述 / Short description | Max 1,000 | `02-short-description.txt` |
| 关键字 / Keywords | Up to 7; each ≤40 chars; ≤21 words | `05-keywords.txt` |
| 版权和商标信息 / Copyright | Max 200 | `06-copyright.txt` |
| 其他许可条款 / Additional license terms | Max 10,000 | `07-license-terms.txt` |
| 开发者 / Developer | Max 255 | `08-developer.txt` |

The **product name is `VoxSelect` in every language**; do not translate the
brand name.

## Recommended order

1. Open **Store listing** and choose the language (top of the page, e.g.
   `中文(中国)`).
2. Paste the matching `01-description.txt` into **说明**.
3. Paste `02-short-description.txt`, `03-features.txt` (one line per feature
   input), `05-keywords.txt` (one keyword per input), `06-copyright.txt`,
   `07-license-terms.txt`, and `08-developer.txt`.
4. Upload the four screenshots from `store/images/<code>/` in this order:
   - `01-general.png` — main settings
   - `02-reading.png` — voice, speed, pitch, volume
   - `03-shortcuts.png` — three global shortcuts
   - `04-credits.png` — contributors and support
5. Upload the brand images from `store/images/common/` once. They are shared by
   all listings:
   - `poster-1440x2160.png` — 9:16 poster, used as the primary Store logo
   - `cool-2160x2160.png` — 1:1 cool image
   - `app-tile-300.png`, `app-tile-150.png`, `app-tile-71.png` — 1:1 tile icons
   - `hero-3840x2160.png` — 16:9 hero, **no product name** (the Store overlays
     the title)
6. Leave **此版本的新增功能** blank for the very first submission if Partner
   Center says that is allowed. For later updates use `04-release-notes.txt`.
7. Repeat for each language.

## Screenshots

The screenshots are captured from the **real running app** in each language by
`scripts/capture-store-screenshots.ps1`. They are 1920 px wide PNGs and contain
no personal text. The Arabic set is right-to-left.

Do not add fake UI text over a screenshot. If you need different pages, run the
capture script again after changing the UI.

## Images: exact dimensions

| File | Dimensions | Purpose |
|---|---|---|
| `app-tile-300.png` | 300×300 | 1:1 app tile |
| `app-tile-150.png` | 150×150 | 1:1 app tile |
| `app-tile-71.png` | 71×71 | 1:1 app tile |
| `poster-1440x2160.png` | 1440×2160 | 9:16 poster / main logo |
| `cool-2160x2160.png` | 2160×2160 | 1:1 cool image |
| `hero-3840x2160.png` | 3840×2160 | 16:9 hero |

The hero image intentionally **does not contain the product name**, matching the
Partner Center requirement for the 16:9 hero artwork. The poster and 1:1 image do
contain the brand name.

Optional Xbox images (584×800 branded key art, 1920×1080 hero, 1080×1080 square)
are not included; the product targets Windows 10/11 desktop only.

## Other fields outside this page

These are usually in **Properties** or **Pricing and availability**, not Store
listing:

- Privacy policy: `https://github.com/Piesong/voxselect/blob/main/docs/PRIVACY.md`
- Support: `https://github.com/Piesong/voxselect/issues`
- Category: Productivity → Utilities (or Productivity)
- System requirements: Windows 10 1903+ / Windows 11, .NET Framework 4.8,
  at least one Windows speech voice
- Restricted capability: `runFullTrust` — see
  `docs/STORE_CAPABILITY_JUSTIFICATION.md`

## Language checklist

- [ ] en-US
- [ ] zh-CN
- [ ] zh-TW
- [ ] ja-JP
- [ ] de-DE
- [ ] es-ES
- [ ] fr-FR
- [ ] pl-PL
- [ ] cs-CZ
- [ ] ar-SA

If Partner Center does not offer a language in the Store listing selector, skip
that listing; the app UI still supports it. Do not put two languages in one
description.
