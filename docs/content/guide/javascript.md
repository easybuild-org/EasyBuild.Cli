---
title: JavaScript
---

EasyBuild.Cli works with [Fable](https://fable.io), so the same F# code can run on .NET and Node.js.

```bash frame=terminal
dotnet fable src/App.fsproj --outDir dist
node dist/Program.js build App.fsproj
```

## Differences with .NET

| Feature | .NET | Node.js |
| --- | --- | --- |
| Exit code | `Cli.run{:fsharp}` and the others return it | `Cli.run{:fsharp}` and the others return `0` right away, and set `process.exitCode` when the handler is done |
| Ctrl+C in an asynchronous handler | Handled immediately | Handled the next time the handler waits for something |
| [Verification](verification.md) | On in a debug build, or if `EASYBUILD_CLI_VERIFY` is `1` or `true` | On if `EASYBUILD_CLI_VERIFY` is `1` or `true` |

On Node.js, you can't wait for the task that `Cli.runWith` returns. Set `process.exitCode` from its
result.
