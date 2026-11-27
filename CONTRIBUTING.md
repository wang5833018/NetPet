# Contributing to NetPet

Thank you for helping improve `NetPet`!

## Development Environment

`NetPet` intentionally requires **zero external SDKs, NuGet packages, or Visual Studio installation**. Any Windows 10/11 machine with built-in **.NET Framework 4.8** can compile and test from PowerShell:

```powershell
# Compile dist\NetPet.exe and copy assets
powershell -ExecutionPolicy Bypass -File .\build.ps1

# Run offline unit tests
.\dist\NetPet.exe --unit-test | Out-String

# Export current route status as JSON (for scripts / AI agents)
.\dist\NetPet.exe --status --json | Out-String
```

## Coding Rules (Important)

1. **Strict C# 5.0 syntax**: `.NET Framework 4.8` ships `csc.exe` (C# 5.0 compiler). Do **not** use C# 6+ features such as string interpolation (`$""`), null-conditional operators (`?.`), expression-bodied members (`=>` outside lambdas), `out var`, `nameof()`, or tuples.
2. **Preserve zero-lag, low-memory rendering**:
   - Keep `RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;` in `Program.Main`.
   - Do **not** use `DropShadowEffect` or `RepeatBehavior.Forever` Storyboard animations (use layered `Border` shadows and the existing idle-throttled animation timer).
3. **Never bundle binaries or personal configs in PRs**: Keep `dist/`, `config.json`, and `*.exe` untracked.
4. **Original pet sprites**: If contributing new sprites under `assets/pets/`, confirm you own the copyright and document attribution in `ASSETS_LICENSE.md`.

## Pull Request Checklist

- [ ] `.\build.ps1` succeeds with zero warnings/errors.
- [ ] `.\dist\NetPet.exe --unit-test` returns `Overall=PASS` and exit code `0`.
- [ ] No hardcoded credentials, personal tokens, or personal `config.json` included.
