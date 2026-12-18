# Project rules for Claude

## What this is

PingRService is a small monitoring service. It walks a configured list of domains in a loop, sends
an HTTP GET to each one and reports two kinds of problems through Serilog to a Telegram chat: a
response status code of 400 or higher, and a TLS certificate that is expired or expires within the
next 30 days. It is shipped as a Docker image (x64 and armv7) and as a Windows archive under
`Published/`. It is **not** a NuGet package: no `GeneratePackageOnBuild`, no push script.

One solution `src/PingRService.sln` with two projects:

- `src/PingRService/PingRService.csproj`, SDK `Microsoft.NET.Sdk.Web`, `OutputType` `Exe`, the
  service itself.
- `src/PingRService.Tests/PingRService.Tests.csproj`, MSTest, added in version 1.0.7.0.

Layout inside `src/PingRService`:

- `Program.cs`: reads the configuration, sets up the Serilog root logger, builds the generic host
  with `ConfigureWebHostDefaults`, `UseSerilog`, `UseWindowsService` and `UseSystemd`. The Kestrel
  endpoint comes from `PingRConfiguration.HttpEndPoint`.
- `Startup.cs`: binds the configuration a second time, registers it plus `PingRService` as a
  singleton and as the `IHostedService`, and wires up routing and controllers.
- `PingRService.cs`: the actual work, an `internal sealed` `BackgroundService`. `ExecuteAsync` loops
  over `TryRunServiceTask` and the heartbeat, `PingDomain` does one request,
  `ValidateServerCertificate` is the certificate callback of the shared `HttpClient`,
  `LogMemoryInformation` writes the heartbeat line.
- `Configuration/PingRConfiguration.cs` and `Configuration/DomainToCheck.cs`: the settings. Both
  have an `IsValid` method that does not return `false`, it throws a `ConfigurationException`.
- `Constants/`: `HeaderKeys` (the `DomainToken` header), `LoggerConfig` (the shared logger
  configuration), `LoggingKeys` (`LoggerType`, `InstanceKey`), `SystemGlobals` (byte size
  formatting).
- `Extensions/`: `IsExpired` for `DateTime` and `DateTimeOffset`, `IsEmptyOrNull` for `IEnumerable`.
- `Exceptions/ConfigurationException.cs`, `GlobalUsings.cs` (all usings of the project),
  `appsettings.json`, `appsettings.Development.json`, `Properties/launchSettings.json`,
  `Dockerfile` and `Dockerfile.armv7`.

Layout inside `src/PingRService.Tests`:

- `PingRConfigurationTests.cs`: the validation messages, the endpoint parsing including the urls the
  hand written parser cannot handle, and the default port.
- `DomainToCheckTests.cs`: the validation messages and the fact that a fresh domain is due for a
  certificate check right away.
- `ExtensionsTests.cs`: `IsExpired` with and without a duration for both timestamp types, and
  `IsEmptyOrNull`.
- `SystemGlobalsTests.cs`: the byte size formatting, its exclusive unit boundaries and its
  dependency on the current culture, which is why it pins the culture in `TestInitialize`.
- `TestDataProvider.cs`: the valid configuration and the valid domain that all test classes start
  from. They are the values of the shipped `appsettings.json`.
- `GlobalUsings.cs`: all usings of the test project.

The tests only cover the public types. `PingRService` itself is `internal sealed` and does real
HTTP, there is no `InternalsVisibleTo` and no mock, keep it that way unless there is a reason.

Repository root: `README.md`, `HowToUse.md` (the configuration sample and the Docker commands),
`Changelog.md`, `License.txt` (MIT), `.gitignore`, `.gitattributes`, the four build scripts and
`Published/<version>/publish.zip` with the Windows binaries of every release. `src/.editorconfig`
holds the code style, `src/.dockerignore` the Docker excludes. The `.github` folder exists but is
empty, there is no pipeline file in this repository.

## Build

```powershell
dotnet build src/PingRService.sln -c Release
```

```powershell
dotnet test src/PingRService.sln -c Release
```

- Single target framework `net11.0` in both projects, no multi-targeting. Nothing in the code is
  Windows specific, the service runs as a Windows service and under systemd alike.
- All build properties live directly in the two `.csproj` files and are duplicated there. There is
  **no** `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled, so every warning breaks the build, NuGet warnings (`NU****`)
  from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Do **not** reference packages that the shared framework already provides
  (`Microsoft.Extensions.Hosting`, `Microsoft.Extensions.Configuration.Json`, `System.Private.Uri`).
  Since .NET 10 restore reports them as `NU1510` and that is an error here. The two hosting
  packages that are **not** part of the framework, `Microsoft.Extensions.Hosting.Systemd` and
  `Microsoft.Extensions.Hosting.WindowsServices`, stay.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.7-1` for the first
  commit after tag `1.0.6`. Never edit a version property or an assembly version by hand. The
  version reaches the log line `Starting {ServiceName}, Version {Version}` at startup.
- Restore needs nuget.org. Several private feeds (DevExpress, Telerik, GitHub packages) are
  configured globally on this machine. If one of them answers 404 for public packages, restore
  fails with `NU1301`. Then build with an explicit source:
  `dotnet build src/PingRService.sln --source https://api.nuget.org/v3/index.json`.
- Tests are MSTest, in the single test project `src/PingRService.Tests`, which follows the same
  package set as the sibling repositories: `Microsoft.NET.Test.Sdk`, `MSTest.TestAdapter`,
  `MSTest.TestFramework`, `coverlet.collector` and `GitVersion.MsBuild`. `dotnet test` runs 38
  tests, they need no network and no fixture outside the repository. Use `Assert.ThrowsExactly`,
  the older `Assert.ThrowsException` is obsolete in MSTest 4 and would break the build.
- Beyond the tests, a behaviour change is verified by running the published service and reading its
  console output: `Starting PingR service`, `Now listening on`, then one `Started cyclic PingR task`
  and `Checking domain ...` per interval and the `Heartbeat` line. Never claim a run happened
  without running it.

## Running it locally

The configuration is mandatory. `PingRConfiguration.IsValid` throws when the domain list is empty
or the Telegram bot token or chat identifier is missing, and `Program.Main` does not catch that, so
a wrong configuration ends in an unhandled `ConfigurationException` before any log line appears.
The `appsettings.json` in the repository contains a placeholder token, which is enough to start.

The service reaches out to the configured domains and to `api.telegram.org`. For a local run, copy
the publish output into a scratch directory, adjust `HttpUrl` there to a free port and start the
executable from that directory. Do not point the run at the working tree.

## Code conventions

Follow the surrounding code, it is consistent throughout every file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members included, no exceptions.
  Types that derive from a framework type additionally carry `<inheritdoc cref="..."/>` and
  `<seealso cref="..."/>` pointing at the base type.
- `Nullable`, `ImplicitUsings` and `LangVersion` defaults are enabled.
- New `using` directives go into `GlobalUsings.cs`, inside the existing `#pragma warning disable
  IDE0065` block, never at the top of a file. The editorconfig requires usings inside the namespace
  (`csharp_using_directive_placement=inside_namespace:warning`), which global usings cannot
  satisfy, that is what the pragma is for. The comment text in that block is German because Visual
  Studio generated it, leave it alone. The one exception in the tree is `using System.Net;` inside
  `PingRService.cs`, which sits below the namespace as the editorconfig wants.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`).
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced. The single exception is the
  `#pragma warning disable Serilog004` around `this.Logger.Error(domainToCheck.LogMessage)`, which
  is needed because the message template comes from the configuration.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **The development settings must not be published.** The web SDK treats every `*.json` file as
  content and copies it to the publish output, so up to version 1.0.6.0 every Docker image and
  every archive under `Published/` contained `appsettings.Development.json`. The csproj now carries
  `<Content Update="appsettings.Development.json" CopyToPublishDirectory="Never" />`. The file is
  still copied to `bin` for local debugging. Any further environment specific settings file needs
  the same line. `.gitignore` never covered that file, it is tracked on purpose.
- **`ASPNETCORE_URLS` is ignored.** `Program.CreateHostBuilder` calls
  `options.Listen(Configuration.HttpEndPoint)`, and an explicit Kestrel listener switches the URL
  configuration off. Verified: with `ASPNETCORE_URLS=http://127.0.0.1:5088` and `HttpUrl` set to
  `http://127.0.0.1:5099` the service listens on 5099. The `ASPNETCORE_URLS="http://*:5000"` in
  both Dockerfiles therefore has no effect, the container listens on whatever `HttpUrl` in the
  mounted `appsettings.json` says (5001 in the shipped file), while the default of
  `PingRConfiguration.HttpUrlConstant` would be 5000. Map the port accordingly.
- **`GetEndpoint` parses the URL by hand.** `url.Replace("//", string.Empty).Split(":")` has to
  yield exactly three parts and the middle one has to parse as an `IPAddress`. Host names do not
  work, only literal addresses, and a trailing slash breaks it.
- **The log template and the enricher have to agree.** Up to version 1.0.6.0 the console template
  in `Program.SetupLogging` named `{Type}` and `{Id}` while `LoggerConfig` enriches events with
  `LoggerType`, so both columns were empty in every single line. The template now names
  `{LoggerType}`. The column is filled for everything that goes through the sub logger of
  `PingRService` and stays empty for the lines the root logger and the framework write, those never
  get that property.
- **The configuration is bound twice.** `Program.ReadConfiguration` builds its own
  `ConfigurationBuilder` for the Kestrel endpoint and the Telegram credentials, `Startup` binds the
  host configuration into a second instance, and that second one is what `PingRService` gets. Both
  read the same file, so the values agree, but they are two objects.
- **Paths in `Program` are relative to the executable, not to the current directory.**
  `CurrentLocation` is `AppContext.BaseDirectory` and feeds both `SetBasePath` and the content root.
  That matters because a Windows service starts with the system directory as its current directory.
  Up to version 1.0.6.0 the `File.Exists` probe for `appsettings.{Environment}.json` used a relative
  path, so the environment specific settings were silently skipped in that case, verified by
  binding a different port from `appsettings.Development.json`. `AddJsonFile` itself was never
  affected, a `ConfigurationBuilder` without `SetBasePath` already resolves against
  `AppContext.BaseDirectory`.
- **Runtime state lives in the configuration object.**
  `DomainToCheck.LastCertificateExpiryCheckTimestamp` is written by the certificate callback. It is
  a settings class in name only.
- **The certificate check is a side effect of the TLS callback.**
  `ValidateServerCertificate` always returns `sslErrors == SslPolicyErrors.None`, the expiry
  logging happens on the way. The domain is identified through the `DomainToken` header that
  `PingDomain` puts on every request, because the callback has no other way to tell which
  configured entry the request belongs to. Removing that header breaks the certificate check
  silently.
- **`HttpClient` is assigned twice.** The field initializer creates one instance, the constructor
  overwrites it with the one that has the certificate callback. Only the second one is ever used.
- **Controllers without controllers.** `Startup` calls `AddControllers`, `AddRazorPagesOptions` and
  `MapControllers`, but the project contains no controller and no Razor page. That is where the
  startup line `No action descriptors found` comes from. The HTTP endpoint exists so that a
  container health check can reach the process, it serves nothing.
- **The csproj file name.** Git tracked it as `PingrService.csproj` while the file on disk and the
  solution both say `PingRService.csproj`. On Windows nobody noticed, on a case sensitive file
  system the solution would not load. Fixed with `git mv`, do not let it drift back.
- **`Published/<version>/publish.zip`** holds the Windows binaries of every release since 1.0.0 and
  grows the repository with every release. They are committed on purpose, `.gitignore` only keeps
  the intermediate `publish/` output directory of the build scripts out.
- **AppVeyor badge without CI in the repository.** `README.md` links an AppVeyor build that is
  configured outside of this repository. `.github/workflows` exists but is empty.

## Releasing

The build scripts carry the version as a literal, and GitVersion takes it from the tag, so the tag
has to exist **before** anything is built. Order as used for 1.0.6:

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.7.0 (2026-08-15)** : Short description.`
3. Bump the image tag in `buildAndUploadDocker.bat` and `buildAndUploadDockerForArm.bat`.
4. Commit that.
5. Tag the commit with the plain version number, no `v` prefix (`1.0.6`, `1.0.5`, ...). The
   existing tags are lightweight tags, create new ones the same way.
6. Build the artifacts from the tagged commit: `buildForWindows.bat`, zip
   `src/PingRService/publish` into `Published/<version>/publish.zip`, and run
   `buildAndUploadDocker.bat` and `buildAndUploadDockerForArm.bat`, which need
   `DOCKERHUB_CLI_TOKEN` in the environment and push to Docker Hub.
7. Commit the archive under `Published/<version>/`.
8. Push the commits and the tag.

Two things about running the scripts in this environment: `NoDefaultCurrentDirectoryInExePath` is
set, so cmd does not find a batch file in the current directory, it has to be called as
`cmd /c "call .\buildForWindows.bat"`. And a `docker run ... ls /app` through the bash tool has its
path rewritten by MSYS into `C:/Program Files/Git/app`, so inspect images from PowerShell.

The version in `Changelog.md` has four parts (`1.0.7.0`), the tag has three (`1.0.7`), the Docker
tag has three as well. Check the result: the executable inside the archive has to report
`FileVersion 1.0.7.0` and a `ProductVersion` without a prerelease suffix. A `ProductVersion` like
`1.0.7-1+Branch...` means it was built before the tag existed.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies) always use real umlauts and ß, never ASCII
  transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration keys
  stay unchanged where umlauts are technically undesirable.
