# NotchPeninsula compile-time API reference

This folder contains the minimal host API surface needed to compile the plugin without pulling the full NotchPeninsula application into the build.

## Provenance

The following files are copied from [GEORGEWWWU/NotchPeninsula](https://github.com/GEORGEWWWU/NotchPeninsula) at tag `NPS-v2.3.6` and are distributed under that project's Apache License 2.0 (see [LICENSE](LICENSE)):

- `src/PluginApi.cs`
- `src/WidgetKit.cs`
- `src/PluginTone.cs`
- `src/LiveWindowApi.cs`
- `src/FontConfig.cs`
- `src/Logger.cs`

`src/RendererStub.cs` and `src/AssemblyInfo.cs` are small build-only additions for this reference project. `RendererStub.cs` lets the unmodified `PluginTone.cs` compile without the host's internal renderer.

`eng/host/NotchPeninsula.dll` is built from this folder. It has assembly name `NotchPeninsula` and version `2.3.6.0`, is marked `Private=false` in the plugin project, and is **never** copied into the plugin release package. At runtime NotchPeninsula itself provides the real assembly.

## Rebuild

With a normal NuGet connection and the .NET 10 SDK:

```powershell
dotnet build .\eng\NotchPeninsula.Ref\NotchPeninsula.Ref.csproj -c Release `
  -p:OutDir=.\eng\host\
```

Only do this when intentionally refreshing the reference from upstream.
