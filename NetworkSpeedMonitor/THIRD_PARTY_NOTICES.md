# Third-party notices

## NotchPeninsula host API reference

- Project: [GEORGEWWWU/NotchPeninsula](https://github.com/GEORGEWWWU/NotchPeninsula) (tag `NPS-v2.3.6`)
- License: Apache License 2.0
- Files: `eng/NotchPeninsula.Ref/src/*` (except `RendererStub.cs` and `AssemblyInfo.cs`) and the compile-only binary `eng/host/NotchPeninsula.dll` built from them.
- Purpose: allows the plugin to compile against the public NPS plugin API without bundling the full host application. The binary is not part of the installable plugin package.

The full upstream license text is at `eng/NotchPeninsula.Ref/LICENSE`.

## SkiaSharp

- Packages: `SkiaSharp 2.88.8` and (for tests/previews) `SkiaSharp.NativeAssets.Win32 2.88.8`
- Project: [mono/SkiaSharp](https://github.com/mono/SkiaSharp)
- License: MIT (native Skia components under BSD-3-Clause). See the package metadata and upstream repository for the full text.
- Purpose: drawing API used by the plugin and by the offscreen preview renderer. SkiaSharp is supplied by NotchPeninsula at runtime and is not included in the plugin release package.
