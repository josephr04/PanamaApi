# 🇵🇦 Panama API

[![CI on master](https://github.com/josephr04/PanamaApi/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/josephr04/PanamaApi/actions/workflows/ci.yml)
[![Quality gate](https://sonarcloud.io/api/project_badges/measure?project=josephr04_PanamaApi&metric=alert_status)](https://sonarcloud.io/dashboard?id=josephr04_PanamaApi)
[![Test coverage](https://sonarcloud.io/api/project_badges/measure?project=josephr04_PanamaApi&metric=coverage)](https://sonarcloud.io/component_measures?id=josephr04_PanamaApi&metric=coverage&view=list)

Panama API is a free, open-source REST API for Panamanian geography, public holidays, airports, presidents and country information. Its 14 GET endpoints return JSON and require no API key.

**[Explore the API in Scalar](https://panama-api.up.railway.app/scalar/v1)** · [OpenAPI specification](https://panama-api.up.railway.app/openapi/v1.json) · [Try a live request](https://panama-api.up.railway.app/api/v1/provinces)

## Quick start

Look up Almirante by its district ID.

```bash
curl -sS "https://panama-api.up.railway.app/api/v1/districts/1"
```

```json
{
  "success": true,
  "data": {
    "id": 1,
    "name": "Almirante",
    "capital": "Almirante",
    "provinceId": 1
  }
}
```

To build an address form, use each selection to populate the next field.

1. Load the [provinces and comarcas](https://panama-api.up.railway.app/api/v1/provinces). Bocas del Toro has ID `1`.
2. Use that province ID to list [its districts](https://panama-api.up.railway.app/api/v1/provinces/1/districts).
3. Use the selected **district ID** to load [the corregimientos of Almirante](https://panama-api.up.railway.app/api/v1/districts/1/corregimientos).

## Endpoint reference

All paths below are relative to `https://panama-api.up.railway.app/api/v1`. Each example opens a live response.

| GET path | Returns | Example |
| --- | --- | --- |
| `/provinces` | Provinces and comarcas | [All provinces and comarcas](https://panama-api.up.railway.app/api/v1/provinces) |
| `/provinces/{id}` | One province or comarca | [Bocas del Toro](https://panama-api.up.railway.app/api/v1/provinces/1) |
| `/provinces/{id}/districts` | Districts in a province | [Districts of Bocas del Toro](https://panama-api.up.railway.app/api/v1/provinces/1/districts) |
| `/districts` | All districts | [District list](https://panama-api.up.railway.app/api/v1/districts) |
| `/districts/{id}` | One district | [Almirante](https://panama-api.up.railway.app/api/v1/districts/1) |
| `/districts/{id}/corregimientos` | Corregimientos in a district | [Corregimientos of Almirante](https://panama-api.up.railway.app/api/v1/districts/1/corregimientos) |
| `/corregimientos/{id}` | One corregimiento | [Corregimiento 1](https://panama-api.up.railway.app/api/v1/corregimientos/1) |
| `/holidays` | Holidays, optionally filtered by `year` or `type` | [2026](https://panama-api.up.railway.app/api/v1/holidays?year=2026) · [National holidays](https://panama-api.up.railway.app/api/v1/holidays?type=National%20Holiday) |
| `/holidays/{id}` | One holiday | [New Year's Day](https://panama-api.up.railway.app/api/v1/holidays/1) |
| `/airports` | Airports and airstrips, optionally filtered by `province` or `category` | [Panamá](https://panama-api.up.railway.app/api/v1/airports?province=PANAM%C3%81) · [Community airstrips](https://panama-api.up.railway.app/api/v1/airports?category=Pista%20Comunitaria) |
| `/airports/{id}` | One airport or airstrip | [Achutupo](https://panama-api.up.railway.app/api/v1/airports/1) |
| `/presidents` | Presidents who served during the requested `year`, or all presidents if omitted | [1999](https://panama-api.up.railway.app/api/v1/presidents?year=1999) |
| `/presidents/{id}` | One presidential record | [Manuel Amador Guerrero](https://panama-api.up.railway.app/api/v1/presidents/1) |
| `/countryinfo` | Capital, currencies, language, borders and country codes | [Panama](https://panama-api.up.railway.app/api/v1/countryinfo) |

**Filter tip.** Preserve accents in province names. The airport filter for Panamá uses `province=PANAM%C3%81`. You can also let curl encode the value.

```bash
curl -sS -G "https://panama-api.up.railway.app/api/v1/airports" --data-urlencode "province=PANAMÁ"
```

## Responses and limits

A successful lookup returns `200 OK` with `success` and `data`. A filtered list can return an empty array. A request for a missing record, such as [province 9999](https://panama-api.up.railway.app/api/v1/provinces/9999), returns `404 Not Found`.

```json
{
  "success": false,
  "message": "Province not found",
  "code": 404
}
```

The API allows **60 requests per minute** and **1,000 per hour** per IP address. Exceeding either limit returns `429 Too Many Requests`.

## Development

The API uses C# and ASP.NET Core 10. [Controllers](Controllers) handle HTTP requests, and [services](Services) call PostgreSQL functions through Dapper and Npgsql. The production service runs in Docker on Railway and connects to PostgreSQL on Neon.

### Build and test

Install the .NET 10 SDK and run these commands from the repository root.

```bash
dotnet restore PanamaApi.slnx
dotnet build PanamaApi.slnx --configuration Release --no-restore
```

The database-backed routes and the full integration suite require a populated PostgreSQL database with the functions used by the services. The repository does not include a database dump. Set `DB_CONNECTION` to an Npgsql connection string for a test database before running the suite. Keep credentials outside the repository.

```bash
dotnet test PanamaApi.Tests/PanamaApi.Tests.csproj --configuration Release --no-build
```

To check the Scalar redirect and simulated error responses without a database, run the [routing and error tests](PanamaApi.Tests/RoutingAndErrorTests.cs) after building.

```bash
dotnet test PanamaApi.Tests/PanamaApi.Tests.csproj --configuration Release --no-build --filter "FullyQualifiedName~RoutingAndErrorTests"
```

### Run locally

Start the API with the HTTP launch profile and open `http://localhost:5289/scalar/v1` in your browser.

```bash
dotnet run --project PanamaApi.csproj --launch-profile http
```

### Continuous integration and deployment

[GitHub Actions](.github/workflows/ci.yml) builds the solution and runs 30 xUnit integration tests on pull requests targeting `master` and on pushes to that branch. The suite covers successful requests, missing records, the redirect to Scalar and simulated service failures.

On pushes to `master`, the workflow sends the Coverlet report to SonarCloud in OpenCover format. Railway waits for GitHub Actions before deploying. A failed workflow blocks that deployment.

## Contributing

Found an incorrect record? [Open an issue](https://github.com/josephr04/PanamaApi/issues/new) with the request URL, the expected value and a link to the source. Pull requests are welcome.
