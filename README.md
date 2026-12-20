# ModularBlazor.Module.SiteTemplates

Templates of the public site's home, section and tag pages: rows of regions, each list with its own view, and the
Widgets module's areas. A runtime module of the [ModularBlazor](https://github.com/soft-square-net/ModularBlazor.Platform)
platform (module id `sitetemplates`, schema `sitetemplates`), generated from the `platform-module-ca` template.

> **Status: phase 1 (server).** The model, versions and the two APIs. Module.Site does not read the templates yet, and
> there are no admin pages.

## A template

One per page kind (`home`, `section`, `tag`), at most 12 rows and 12 regions. A row has 1 to 3 regions whose widths
add up to at most 12. Every template has exactly one `main` region.

| Type | Takes | Shows |
| --- | --- | --- |
| `main` | `display`, `limit` (1 to 100) | the page's own list, with paging |
| `posts` | `source`, `display`, `limit` (1 to 20), `title` | a fixed list: `latest`, a `term`, a post `kind` or a `concept` |
| `widgets` | `area` | one Widgets area of that page kind |
| `text` | `title`, `text` | a heading and plain text, per language |

## API (under `/api/sitetemplates`)

| Route | Who | Does |
| --- | --- | --- |
| `GET /templates` | `sitetemplates.read` | the current templates (version 0: none saved) |
| `PUT /templates` | `sitetemplates.manage` | save as the next version; `version` is the one opened (409 if stale) |
| `GET /templates/history`, `/history/{version}` | `sitetemplates.manage` | who changed them, and one version |
| `POST /templates/restore/{version}` | `sitetemplates.manage` | save an earlier version again |
| `GET /public/page?kind=&lang=` | anonymous | one kind's template in one language; 404 when it has none |

A save publishes `sitetemplates.changed.v1` `{ "tenant", "version" }` through the outbox.

## Building

```powershell
dotnet build
```

```powershell
dotnet test
```

After a model change, add a migration for every database with the platform's `src/WebApi/scripts/Add-Migration.ps1`
(`-MigrationsDir Data/Migrations -Namespace soft.square.net.WebApi.Modules.SiteTemplates.Infrastructure.Data.Migrations`).
