# AGENTS.md — fork contract

Etherna YoutubeDownloader is a long-lived fork of
[YoutubeExplode](https://github.com/Tyrrrz/YoutubeExplode). It follows upstream by merging
upstream release tags and carries a small, deliberate delta. This file is the contract for
whoever merges the next upstream release, human or agent: what the fork renames, what it
removes, what it adds, and how a release is verified and published.

**Upstream baseline: 6.6.4** (merge chain: … → 6.4.4 → 6.5.3 → 6.5.7 → 6.6.3 → 6.6.4).

## Branches, remotes, tags

- Fork branch: `main`, on `origin` (`Etherna/youtube-downloader`). Releases are cut from it.
- Upstream remote: `youtubeExplode` (`Tyrrrz/YoutubeExplode`). Its default branch is `prime`
  since 6.6; `master` is no longer updated. Release tags are bare versions (`6.6.3`, `6.6`).
- Fork release tags: `eth-vX.Y.Z` (`GitVersion.yml` sets `tag-prefix: 'eth-v'`). X.Y.Z is the
  fork's own version, not upstream's. Up to 6.6.3 it was the upstream version the release
  merged; `eth-v6.6.4` is a fork-only release on upstream 6.6.3, upstream then published a
  6.6.4 of its own, and the fork carries it from `eth-v6.6.5`. Which upstream version a
  commit carries is the "Upstream baseline" line above, never the number of its tag.

## Rename rules

Only paths, assemblies and packages are renamed:

| Upstream | Fork |
|---|---|
| `YoutubeExplode/YoutubeExplode.csproj` | `YoutubeDownloader/YoutubeDownloader.csproj` |
| `YoutubeExplode.Converter/`, `.Tests/`, `.Converter.Tests/`, `.Demo.Cli/`, `.Demo.Gui/` | `YoutubeDownloader.*` (directory and project file) |
| assemblies `YoutubeExplode`, `YoutubeExplode.Converter` | `YoutubeDownloader`, `YoutubeDownloader.Converter` |
| packages `YoutubeExplode`, `YoutubeExplode.Converter` | `Etherna.YoutubeDownloader`, `Etherna.YoutubeDownloader.Converter` (`<PackageId>Etherna.$(AssemblyName)</PackageId>`) |
| `License.txt` | `LICENSE`, with the Etherna copyright lines added |

Deliberately kept with the upstream name:

- every C# namespace and type (`namespace YoutubeExplode…`, `YoutubeExplodeException`, …).
  Source files are identical to upstream apart from the fork delta below: never run a
  namespace rename;
- the strong-name seed `<AssemblyOriginatorKeySeed>YoutubeExplode</AssemblyOriginatorKeySeed>`
  in `Directory.Build.props`;
- the upstream body of `Readme.md` (below the fork preamble) and of
  `YoutubeDownloader.Converter/Readme.md`: the library name in prose, headings and code
  samples. Only what names the package to install is the fork's (item 6 of the fork delta).

Since only paths change, git's rename detection carries upstream edits onto the fork paths.
After a merge the rename work is limited to:

- the `ProjectReference` paths of the five projects that reference another one: upstream's
  path style (`../X/X.csproj`) with the fork's project names;
- files upstream adds inside a renamed directory: git reports `CONFLICT (file location)` and
  has already placed them under `YoutubeDownloader*/` — accept them with `git add`.

Residue check: `git ls-files | grep '^YoutubeExplode'` is empty, and no `.csproj`, `.props`,
`.sln`, `.json` or `.yml` matches `YoutubeExplode[./\\]|Deorcify|favicon`.

## Files the fork does not track

Delete them again after every merge. They come back as modify/delete conflicts when upstream
edits them, and with no conflict at all when upstream adds new ones:

- upstream's GitHub configuration: everything under `.github/` except the fork's own
  `workflows/nuget-stable-deploy.yml` and `workflows/aot-compatibility.yml`
  (`workflows/main.yml`, `dependabot.yml`, `release.yml`, issue templates);
- upstream's branding: `favicon.ico`, `favicon.png` and every project reference to them
  (`PackageIcon`, the `None Include="../favicon.png"` item, `ApplicationIcon`, the
  `AvaloniaResource`, the `Icon` attribute of the demo window);
- upstream's solution file (`YoutubeExplode.slnx`, `YoutubeExplode.sln` before 6.6). The fork
  keeps its own `YoutubeDownloader.sln`, and exactly one solution file may exist at the root
  because CI runs `dotnet build` with no arguments. A project upstream adds or removes must
  be mirrored in `YoutubeDownloader.sln` by hand.

Everything else upstream ships is tracked, including the test and demo projects,
`.devcontainer/` and `Contributing.md`.

Fork-owned files, absent upstream: `AGENTS.md`, `GitVersion.yml`, `YoutubeDownloader.sln`,
`YoutubeDownloader/IYoutubeClient.cs`, `YoutubeDownloader.Converter/Converter.Subtitles.cs`,
`YoutubeDownloader.Converter.Tests/EmbeddedCaptionSpecs.cs`,
`YoutubeDownloader.Tests/ClosedCaptionResponseSpecs.cs`,
`YoutubeDownloader.AotCompatibility/`, `.github/workflows/nuget-stable-deploy.yml`,
`.github/workflows/aot-compatibility.yml`, `.idea/`.
`.assets/demo.png` differs from upstream's: keep the fork's on conflict.

## Fork delta

The complete list of what differs from upstream beyond the renames. Anything else that
differs is a merge mistake.

1. **`IYoutubeClient`** (`YoutubeDownloader/IYoutubeClient.cs`): an interface exposing the
   `Channels`, `Playlists`, `Search` and `Videos` clients, implemented by `YoutubeClient`
   (`public class YoutubeClient : IYoutubeClient, IDisposable`). Consumers inject it.
   *Audit rule*: when upstream adds, removes or renames a public member of `YoutubeClient`,
   mirror it in the interface.
2. **No Deorcify.** Upstream's main project references the `Deorcify` package, which limits
   the library's availability in Russia and Belarus. The fork removes the `PackageReference`
   and also its `PackageVersion` in `Directory.Packages.props`: with the version gone, a
   reference that slips back in through a merge fails the restore (NU1010) instead of
   shipping unnoticed.
   *Audit rule*: after each merge `grep -il deorcify */obj/project.assets.json` finds
   nothing, and new upstream dependencies are checked for equivalent behaviour.
3. **No upstream political statements or branding.** `Readme.md` has the fork preamble
   prepended and loses the badges, the donation banner, the icon and upstream's statement on
   the terms of use (a "Terms of use" section up to 6.6.3, since 6.6.4 a quote block above the
   description of the library); in `Directory.Build.props` the package `Description` is
   upstream's without its closing note on Russia and Belarus.
4. **Packaging identity**, in `Directory.Build.props` and the two packable projects:
   Etherna `Company` and `Copyright`, `PackageId` `Etherna.*`, the fork's project and
   repository URLs, `PackageLicenseFile` `LICENSE` (packed from the repository root) in place
   of `PackageLicenseExpression`, `PackageReadmeFile` `Readme.md` (the root `Readme.md` packed
   into the main package, `YoutubeDownloader.Converter/Readme.md` into the converter's;
   upstream packs no readme), symbol packages (`snupkg`), `ContinuousIntegrationBuild`,
   `NoWarn` CS1591.
5. **Versioning by GitVersion.** `Directory.Build.props` has no `<Version>`; the two packable
   projects reference `GitVersion.MsBuild`, whose version is pinned in
   `Directory.Packages.props` like every other package (central package management: a
   `PackageReference` carries no `Version`).
   `GitVersion.yml` has the structure of GitVersion 7, with the tag prefix under
   `calculation`.
   `Directory.Build.props` carries three settings for it:
   - `GitVersionOutputFile`, one version file per build instance
     (`obj/gitversion.<target framework>.json`). By default GitVersion.MsBuild keeps one file
     per project, `obj/gitversion.json`, which every build instance rewrites and reads back:
     the inner builds of the five target frameworks run in parallel, and one that reads the
     file while another has truncated it fails with
     `JsonException: The input does not contain any JSON tokens`;
   - `GitVersion_CommandLineArguments` with `--telemetry-opt-out`: GitVersion 7 can send
     sampled usage data of its command line tool to PostHog Cloud, and the package runs that
     tool in every build instance;
   - `IncludeSourceRevisionInInformationalVersion` set to `false`: GitVersion 7 leaves the
     assembly version attributes to the SDK, which would append the commit to an
     informational version that already ends with it.

   The release workflow packs with `--no-build -p:BuildProjectReferences=false` for the
   reason of the first setting: the outer build of a project has its own file,
   `obj/gitversion..json`, and without the property GitVersion runs twice on the one of
   `YoutubeDownloader`, for its own pack and for the version `YoutubeDownloader.Converter`
   asks of it.
   *Audit rule*: after each merge `Directory.Build.props` still carries the three settings.
6. Readme files name the fork's packages wherever they tell what to install: in `Readme.md`
   the converter bullet of the "See also" list and the "Install" line; in
   `YoutubeDownloader.Converter/Readme.md` the two badges and the "Install" line. They use
   `Etherna.YoutubeDownloader` and `Etherna.YoutubeDownloader.Converter` for names, nuget.org
   links and badges, and the `YoutubeDownloader.Converter` directory for the links to the
   converter. In `Readme.md` those links and the demo image are absolute URLs on the fork's
   `main` branch (`github.com/Etherna/youtube-downloader/tree/main/…`,
   `raw.githubusercontent.com/Etherna/youtube-downloader/main/…`): the file is also the
   readme of the package on nuget.org, where relative targets do not resolve.
7. Demo projects: no application icon and no window icon — `Views/MainWindow.axaml` of the
   GUI demo loses upstream's `Icon="/favicon.ico"`, which makes the window fail at startup
   when the asset is missing.
8. **No internalized dependencies.** Upstream marks five package references with
   `Internalize="true" PrivateAssets="all"` (AngleSharp, PowerKit and PowerKit.Json in the
   main project, where JsonExtensions was up to 6.6.3, CliWrap and PowerKit in the
   converter), and `Binternal` merges those packages into the two assemblies. The fork
   removes the two attributes, so the packages
   are ordinary dependencies of `Etherna.YoutubeDownloader` and
   `Etherna.YoutubeDownloader.Converter`, as AngleSharp and CliWrap were up to 6.5.7.
   It also removes the `Binternal` reference of the two projects and, as for Deorcify, its
   `PackageVersion`: a reference that comes back through a merge fails the restore
   (NU1010).
   The merged assemblies cannot be compiled ahead of time (measured with upstream's
   references of 6.6.3, not again with the ones of 6.6.4). `JsonExtensions.dll` and
   `CliWrap.dll` carry their own copy of PowerKit, and below net10.0 they, PowerKit and
   the project each carry their own PolyShim polyfills; ILRepack (2.0.44 in Binternal
   1.0.2, 2.0.46 in 1.0.3) adds the nested types of a type it has already imported a
   second time, and the native AOT compiler crashes on the duplicated type definitions:
   in a net8.0 or net9.0 app, and in a net10.0 app that preserves one of the assemblies
   whole.
   *Audit rule*: after each merge no project file contains `Internalize=` or `Binternal`.
   The attributes alone must not come back either: without `Binternal`, `PrivateAssets="all"`
   ships a package that lacks the dependency. The publish of the AOT probe does not notice
   it, because the native compiler turns the code that needs the missing assembly into a
   throw; the tests and the probe binaries fail on it at run time. The item can go once the
   AOT probe (see Verification) publishes with upstream's references restored.
9. **Embedded subtitles keep every caption.** Upstream passes `-fix_sub_duration` to FFmpeg
   for each subtitle input (`Converter.ProcessAsync`), so that a caption with a duration that
   is not valid doesn't fail the conversion
   ([YoutubeExplode issue 756](https://github.com/Tyrrrz/YoutubeExplode/issues/756)). With
   that option FFmpeg sets the duration of a subtitle when the next one of the same input
   arrives, and never writes the last one: every embedded track loses its last caption, and
   a track of a single caption comes out empty.
   The fork removes the option and writes the subtitle files by itself. In
   `PopulateSubtitleInputsAsync` the call to `ClosedCaptionClient.DownloadAsync` is replaced
   by `DownloadSubtitlesAsync`, in the fork-owned `Converter.Subtitles.cs`, which writes the
   same SRT file with the durations fixed:
   - a caption ends when the next one in time starts, at the latest, which is what the
     option did to every caption it wrote;
   - a caption whose text is made of line breaks only doesn't count as the next one:
     FFmpeg doesn't read it, so with the option it never ended the caption before it.
     Auto-generated tracks have one before almost every caption with text;
   - a caption lasts 12 hours at most, as the longest video YouTube accepts: nothing else
     bounds the last one, and FFmpeg's MP4 muxer fails on a subtitle that lasts
     `int.MaxValue` units of the time base of its stream, which is 24 days with the
     millisecond of item 10;
   - a caption that ends before it starts is written with no duration.

   *Audit rule*: after each merge `Converter.cs` has no `-fix_sub_duration` and still calls
   `DownloadSubtitlesAsync`: `EmbeddedCaptionSpecs` fails when either comes back. When
   upstream changes how `ClosedCaptionClient.WriteToAsync` writes a caption (the timestamps,
   the replacement of the arrow sequence in the text), mirror the change in
   `DownloadSubtitlesAsync`. The item can go once upstream's converter writes the last
   caption.
10. **Embedded subtitles keep their times in an MP4.** FFmpeg gives the `mov_text` streams
    of an MP4 a time base of one microsecond, and its muxer can't store more than
    `int.MaxValue` units of it, 35:47, between the end of a subtitle and the start of the
    next one, nor before the first one. It logs `Packet duration: … is out of range`, writes
    the subtitle right after the previous one, or at zero when it is the first, does the same
    to every subtitle that follows, and exits with 0.
    The fork passes `-time_base:s 1/1000` next to `-c:s mov_text` (`Converter.ProcessAsync`):
    with a millisecond the limit is 24 days. The duration of a subtitle has the same limit:
    without the option the muxer refuses one that lasts longer than 35:47, so the 12 hours of
    item 9 need it.
    *Audit rule*: after each merge `Converter.cs` still passes `-time_base:s 1/1000` for an
    MP4 with subtitles: `EmbeddedCaptionSpecs` fails without it. The item can go once
    upstream's converter keeps the times.
11. **A track with no captions doesn't fail the download.** The subtitle file of a closed
    caption track with no captions is empty. Upstream passes it to FFmpeg without its format,
    FFmpeg can't tell what it is (`Error opening input: Invalid data found when processing
    input`), and the whole conversion fails. Upstream met it in
    [YoutubeExplode issue 671](https://github.com/Tyrrrz/YoutubeExplode/issues/671) and
    stopped leaving out the captions made of whitespace, so that the file is not empty; a
    track that still comes out with no captions fails as before.
    The fork passes `-f srt` before the `-i` of each subtitle input (`Converter.ProcessAsync`):
    the track becomes a subtitle stream with no captions. The track is not left out of the
    file, because a consumer can match the subtitle streams to the tracks it asked for by
    their position, as Etherna Video Importer does.
    *Audit rule*: after each merge `Converter.cs` still passes `-f srt` before each subtitle
    input: `EmbeddedCaptionSpecs` fails without it. The item can go once upstream's
    converter takes a track with no captions.
12. **A response that is not a closed caption track fails with the library's exception.**
    When the response to the request of a track is not an XML document, as one with no
    content is, upstream lets the exception of the parser through:
    `XmlException: Root element is missing`. It tells nothing of what happened, and a
    consumer that handles `YoutubeExplodeException` doesn't see it.
    In `ClosedCaptionController.GetClosedCaptionTrackResponseAsync` the fork catches the
    `XmlException` of `ClosedCaptionTrackResponse.Parse` and throws a
    `YoutubeExplodeException` with its message. The request still fails: the response is not
    taken as a track with no captions, because the captions YouTube didn't return would be
    missing from the result without a notice.
    *Audit rule*: after each merge the controller still catches the `XmlException`:
    `ClosedCaptionResponseSpecs` fails without it. The item can go once upstream reports
    such a response with an exception of the library.
13. **The fork is on .NET 10.** Upstream moved to .NET 11 in 6.6.4: `global.json` asks for
    the SDK 11.0.100, the two libraries add `net11.0` to their target frameworks, and the
    test and demo projects target `net11.0` alone. The fork keeps the SDK 10.0.100 in
    `global.json`, leaves `net11.0` out of the target frameworks of the two libraries, and
    keeps `net10.0` in the four test and demo projects: seven lines in seven files, and no
    source change, because the code of 6.6.4 builds with the SDK 10. The two workflows set
    up the SDK `10.0.x`, and the AOT probe targets `net10.0;net8.0`. The packages have no
    `net11.0` build: a net11.0 application resolves the net10.0 one.
    [YEF-32](https://etherna.atlassian.net/browse/YEF-32) tracks the upgrade, and lists
    what to restore.
    *Audit rule*: after each merge no `.csproj` and no `global.json` names `net11.0` or an
    SDK 11, and the code still builds with the SDK 10. When it no longer does, because
    upstream uses a language feature or an API the SDK 10 lacks, the choice is between
    YEF-32 and a change to upstream's source, which is new fork delta: it is the
    maintainer's to make. The item goes with YEF-32.

`Converter.cs` carries no other fork delta. The `-movflags faststart` patch the fork had
since 2023 was removed in 6.6.3: the 6.5.7 merge had left it applied only when subtitles were
embedded, and the known consumer re-encodes the downloaded file anyway. Mind that the
converter always remuxes through FFmpeg, so its MP4 output has the `moov` atom at the end
even though YouTube serves it first: a consumer that plays or serves the converter's output
directly has to add fast-start in its own pipeline.

### What upstream's build system does to the fork (since 6.6)

- **Central package management**: all versions live in `Directory.Packages.props`.
- **Strong naming** through `Snek`: assemblies are signed with a key derived from
  `AssemblyOriginatorKeySeed`. The fork keeps upstream's seed, which gives
  `PublicKeyToken=38e8701660f6cf4a`. Changing the seed changes the assembly identity for
  every consumer.
- **Internalized dependencies** through `Binternal` (`Internalize="true"`): upstream merges
  AngleSharp, PowerKit and PowerKit.Json into its main assembly, CliWrap and PowerKit into
  the converter's. The fork does not (item 8 of the fork delta): here they are package
  dependencies, and `Binternal` is not referenced.
- **Language version**: no project sets `LangVersion`, in the fork as upstream. The projects
  referencing `PolyShim` get `latest` from that package's props, the others the default of
  their target framework, which is C# 12 for the net8.0 build of the AOT probe.

## Merging an upstream release

Conflict classes to expect, and how each resolves:

- `rename/delete` — upstream deleted a file the fork only renamed: `git rm`, after checking
  that the fork's blob equals the baseline's (`git rev-parse HEAD:<fork path>` against
  `<baseline>:<upstream path>`);
- `modify/delete` — a file from "Files the fork does not track": `git rm`;
- `file location` — a new upstream file in a renamed directory: `git add`;
- content conflicts in the project files, `Directory.Build.props`, `Readme.md` and
  `Converter.cs`: take upstream's side and re-apply the delta listed above;
- the target frameworks and the SDK of `global.json` (item 13 of the fork delta): at 6.6.4
  upstream's values came in with no conflict, on lines the fork had left alone, and from now
  on they conflict whenever upstream changes them again. Either way the merge commit takes
  upstream's values, and a follow-up commit, `keep the fork on .NET 10`, re-applies the
  fork's: the merge commit carries upstream's hunks alone, and the follow-up is the whole
  difference.

Whole-merge check, before committing: for every file upstream touched, the fork's diff
against upstream must be the same on both sides of the merge —
`diff <(git show <baseline>:<upstream path>) <(git show HEAD:<fork path>)` against
`diff <(git show <tag>:<upstream path>) <(git show :<fork path>)`. Only the hand-resolved
files may differ, and each must show exactly the delta listed above.

## Verification

```
dotnet build -c Release --no-incremental
dotnet test YoutubeDownloader.Tests -c Release --no-build
dotnet test YoutubeDownloader.Converter.Tests -c Release --no-build
dotnet pack -c Release --no-build -p:BuildProjectReferences=false -o <scratch dir outside the repo>
dotnet publish YoutubeDownloader.AotCompatibility -c Release -r <rid> -f net10.0 -o <scratch dir>/net10.0
dotnet publish YoutubeDownloader.AotCompatibility -c Release -r <rid> -f net8.0 -o <scratch dir>/net8.0
<scratch dir>/net10.0/YoutubeDownloader.AotCompatibility <video ID> <scratch dir>/net10.0.mp4
<scratch dir>/net8.0/YoutubeDownloader.AotCompatibility <video ID> <scratch dir>/net8.0.mp4
```

- The build covers netstandard2.0, net6.0, net7.0, net8.0 and net10.0 and treats warnings as
  errors.
- The tests are upstream's and talk to live YouTube; the converter ones also download FFmpeg.
  They need a network YouTube does not treat as a bot, which is why CI keeps them commented
  out: run them locally before a release. At 6.6.4, with the tests of the fork: 173 passed
  and 8 skipped by upstream, 16 passed.
- `EmbeddedCaptionSpecs`, in the converter tests, is the fork's and needs FFmpeg only: a fake
  HTTP handler serves the media stream and the closed caption track. It pins items 9, 10
  and 11 of the fork delta, and adds 4 tests to the 12 of upstream.
- `ClosedCaptionResponseSpecs`, in the tests of the main project, is the fork's and needs no
  network: a fake HTTP handler answers the request of the track. It pins item 12 of the fork
  delta, and adds 1 test to the ones of upstream.
- The two publishes compile the libraries ahead of time, through the fork's probe
  `YoutubeDownloader.AotCompatibility`: both assemblies are rooted, so all of their code is
  compiled, and a trim or AOT warning is an error. The net10.0 probe takes the net10.0
  assemblies, the net8.0 one the net8.0 assemblies (the net7.0 ones up to 6.6.3, when the
  libraries had no net8.0 build). They need the native toolchain of the
  platform (clang on Linux, `<rid>` `linux-x64`). The binaries then run the public API
  against live YouTube, on the network the tests need, and with an output path they also
  download the video and mux it through the FFmpeg found on the `PATH`. CI repeats the two
  publishes on every pull request (`.github/workflows/aot-compatibility.yml`), after
  checking the audit rule of item 8 on the project files; it does not run the binaries.
  An upstream merge pushed straight to `main` opens no pull request: there the local run
  is the only one.
- Only items 8 to 12 of the fork delta are pinned, by the probe, by `EmbeddedCaptionSpecs`
  and by `ClosedCaptionResponseSpecs`: the whole-merge check above is what protects the rest.
- The pack is the one of the release workflow: it packs the build of the first command, and
  the property makes GitVersion run once per project (item 5 of the fork delta). The property
  needs `--no-build`: in a pack that builds, it stops a project from building the ones it
  references.
- The pack must produce exactly `Etherna.YoutubeDownloader.X.Y.Z.nupkg`,
  `Etherna.YoutubeDownloader.Converter.X.Y.Z.nupkg` and their `.snupkg`.

## Release

1. Tag the tip of `main` — the merge commit or the last follow-up commit — `eth-vX.Y.Z`.
2. Pack locally and check names and version before pushing: GitVersion reads the version
   from the tag, while an untagged commit after the merge gets the next patch number as a
   pre-release (`6.6.5-3`: the number counts the commits since the last tag).
3. `git push origin main eth-vX.Y.Z`. The tag triggers
   `.github/workflows/nuget-stable-deploy.yml`: build, pack and push to nuget.org.
4. The push uses nuget.org trusted publishing: `NuGet/login@v1` with the organization secret
   `NUGET_USER`, matched on nuget.org by a Trusted Publishing policy (owner `etherna`) bound
   to the repository `Etherna/youtube-downloader` and to the workflow file
   `nuget-stable-deploy.yml`. There is no stored API key, and renaming the workflow file
   breaks the policy.
5. The release is done when the workflow run is green and its push step lists both packages.

## Commit conventions

- merge commit: `merge YTExplode X.Y.Z`, no body;
- follow-up commits: short, lowercase, imperative (`update github workflow`,
  `remove faststart flag`);
- baseline update of this file: `update AGENTS.md upstream baseline to X.Y.Z`.
