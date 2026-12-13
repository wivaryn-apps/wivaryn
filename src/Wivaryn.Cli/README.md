# Wivaryn CLI

The Wivaryn CLI provides project-local commands for developing and publishing Wivaryn applications.

```sh
dotnet wivaryn dev
dotnet wivaryn check
dotnet wivaryn build
dotnet wivaryn publish -r linux-x64
```

- `dev` runs `dotnet watch run`.
- `check` runs `dotnet test`.
- `build` and `publish` produce a Release NativeAOT single-file application. Pass `-r` to select a target RID and `-o` to choose the output directory.

The CLI is installed as a local .NET tool through the generated project's `.config/dotnet-tools.json` manifest. Restore it with `dotnet tool restore`.

macOS development builds include a separate inspector helper used by `Command+Option+I`. It is not part of the application package and must not be added to App Store builds.

Documentation: https://wivaryn.github.io/wivaryn/
