# ModularBlazor.Module.SiteTemplates

Templates of the public site's home, section and tag pages: rows of regions, each list with its own view, and the
Widgets module's areas. A runtime module of the [ModularBlazor](https://github.com/soft-square-net/ModularBlazor.Platform)
platform (module id `sitetemplates`, schema `sitetemplates`), generated from the `platform-module-ca` template.

> **Status: phases 1 to 4.** The model, versions, the two APIs and the admin pages. Module.Site draws the templates.

## A template

One per page kind (`home`, `section`, `tag`), at most 12 rows and 12 regions. A row has 1 to 4 regions whose widths
add up to at most 12. Every template has exactly one `main` region.

| Type | Takes | Shows |
| --- | --- | --- |
| `main` | `display`, `block`, `limit` (1 to 100) | the page's own list, with paging |
| `posts` | `source`, `display`, `block`, `limit` (1 to 20), `title` | a fixed list: `latest`, a `term`, a post `kind`, a `concept` or the `page`'s own posts |
| `widgets` | `area` | one Widgets area of that page kind |
| `text` | `title`, `text` | a heading and plain text, per language |

The source `page` is for `section`, `tag`, `author` and `kind` templates: the newest posts of whatever the page is about, so
one template can open every section with that section's own lead story. The main list goes on without them.

`block` is how the site lays the posts out; without it a list shows each post in its `display`:

| Block | Shows |
| --- | --- |
| `lead` | one large story: picture, headline, summary |
| `list` | headlines with summaries, one under the other |
| `digest` | a story with its picture, then headlines |
| `cards` | a grid of equal picture cards |
| `feature` | a wide picture beside its story and further headlines |
| `carousel` | cards in one line that scrolls sideways |
| `reel` | the same on a dark band across the page |

## API (under `/api/sitetemplates`)

| Route | Who | Does |
| --- | --- | --- |
| `GET /templates` | `sitetemplates.read` | the current templates (version 0: none saved) |
| `PUT /templates` | `sitetemplates.manage` | save as the next version; `version` is the one opened (409 if stale) |
| `GET /templates/history`, `/history/{version}` | `sitetemplates.manage` | who changed them, and one version |
| `POST /templates/restore/{version}` | `sitetemplates.manage` | save an earlier version again |
| `PUT /menu` | `sitetemplates.manage` | save the main menu as the next version; `menu: null` removes it |
| `GET /public/page?kind=&lang=` | anonymous | one kind's template in one language, and for `section` the sections' own templates in `sections`; 404 when it has none |
| `GET /public/menu?lang=` | anonymous | the main menu in one language; 404 when none was made |

A save publishes `sitetemplates.changed.v1` `{ "tenant", "version" }` through the outbox.

## Page kinds

`home`, `section`, `tag`, `author`, `kind` (the list page of a post type) and `post` (a post that has no design of its
own; its `main` region is the article, and a designed post keeps its design). `author` and `kind` pages have no widget
areas.

## A section's own template

The `section` template is the default of every section page. A section can have a template of its own instead: `sections`, by
the section term's slug, at most 40, with the rules of a `section` template. A section without one uses the default; a
sub-section does not take its section's. They are part of the same version as the rest: a `PUT` without `sections` keeps
them, one with an empty `sections` removes them all. A template whose section is renamed or gone is kept and not used.

## The main menu

Up to 12 sections, each with up to 20 sub-sections (two levels), in the editor's order and with a label per language. It is
part of the same versioned document as the templates: saving one keeps the other, and a restore brings back both. Without a
menu Module.Site shows the sections of its home page; a menu without sections shows none.

## Admin pages

`Module.SiteTemplates` adds **Site templates** to the app's menu: rows and blocks as forms for each page kind, with
suggestions for sections, topics and post types, a preview, and the history with restore. The preview of the section, tag,
author and post type pages is for one section, tag, author or type, chosen above it, and picks the posts as the site does. Under section
pages, "Template for" opens the default template or one section's own, which starts as a copy of the default. **Main menu** lists the site's
sections as a tree: tick the ones to show, name and order them. In Arabic, sections go by the names Module.Content's
categories give them (`nameAr`), and a newly ticked section starts with them. The module calls the API through
`WebApi.Modules.SiteTemplates.Client`, generated from `src/openapi/sitetemplates.json`; after an API change export that
document again with the platform's `src/WebApi/scripts/Export-ModuleOpenApi.ps1`.

## Building

```powershell
dotnet build
```

```powershell
dotnet test
```

After a model change, add a migration for every database with the platform's `src/WebApi/scripts/Add-Migration.ps1`
(`-MigrationsDir Data/Migrations -Namespace soft.square.net.WebApi.Modules.SiteTemplates.Infrastructure.Data.Migrations`).
