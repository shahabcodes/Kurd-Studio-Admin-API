# Kurd Studio Admin API

[![CI](https://github.com/shahabcodes/Kurd-Studio-Admin-API/actions/workflows/ci.yml/badge.svg)](https://github.com/shahabcodes/Kurd-Studio-Admin-API/actions/workflows/ci.yml)

The REST API behind the Kurd Studio admin panel, where an artist manages the artworks, writings, images and messages on their portfolio site. Built with .NET 10 Minimal APIs, Dapper and SQL Server.

## The Kurd Studio system

| Repository | What it does |
|---|---|
| **Kurd-Studio-Admin-API** (this one) | Signed-in API for managing content |
| [Kurd-Studio-Web-API](https://github.com/shahabcodes/Kurd-Studio-Web-API) | Public API for the portfolio site and contact form |
| [Kurd-Studio-Web](https://github.com/shahabcodes/Kurd-Studio-Web) | Public Angular site |
| [Kurd-Studio-Admin-Web](https://github.com/shahabcodes/Kurd-Studio-Admin-Web) | Angular admin panel |
| [Kurd-Studio-Admin-Android](https://github.com/shahabcodes/Kurd-Studio-Admin-Android) | Android admin app in Kotlin |

Both APIs use the same SQL Server database.

## Features

- **Sign-in:** BCrypt password hashes, 15-minute JWT access tokens, and refresh tokens that are replaced each time they are used.
- **Content:** create, edit and delete artworks and writings, one at a time or in batches.
- **Images:** upload up to 20 MB, with a 400 px thumbnail made by SkiaSharp.
- **Site:** profile, hero section, settings, navigation and social links.
- **Messages and dashboard:** read contact messages and see content totals.

## How it is organised

```
Endpoints/      Routes, grouped by feature
Validators/     FluentValidation rules for requests
Repositories/   Data access: Dapper, mostly calling stored procedures
Auth/           JWT and refresh token creation
Extensions/     Service registration, authentication and CORS
tests/          Unit and API tests
```

## Run it locally

You need the .NET 10 SDK and SQL Server LocalDB.

1. Create the database with the scripts in [Kurd-Studio-Web-API/Database](https://github.com/shahabcodes/Kurd-Studio-Web-API/tree/main/Database).
2. Set a signing key of at least 32 characters. The API will not start without one.
   ```bash
   dotnet user-secrets set "JwtSettings:Secret" "<your own long random value>"
   ```
3. Start it on the port the admin panel expects:
   ```bash
   dotnet run --environment Development --urls http://localhost:5001
   ```
   Swagger is at `http://localhost:5001/swagger`.

> The admin tables and `usp_Admin_*` stored procedures are not in the scripts yet, so signing in needs them added first.

In production, set `JwtSettings__Secret`, `ConnectionStrings__DefaultConnection` and `Cors__AllowedOrigins__0` as environment variables.

## Tests

```bash
dotnet test tests/KurdStudio.AdminApi.Tests
```

The tests run the real request pipeline in memory with the repositories replaced, so they need no database. They cover sign-in, refresh token replacement, access control on admin routes, validation, and creating, deleting and uploading content. The stored procedures are not covered.
