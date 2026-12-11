---
title: JavaScript
---

EasyBuild.Cli works with [Fable](https://fable.io), so the same F# code can run on .NET and Node.js.

Add the NuGet package to your Fable project and compile it:

```bash frame=terminal
dotnet add package EasyBuild.Cli
dotnet fable src/App.fsproj --outDir dist
node dist/Program.js build App.fsproj
```

Keep the same `[<EntryPoint>]` function as on .NET: Fable calls it automatically with
`process.argv.slice(2)`, so `argv` only contains the arguments after the script name.

## Differences with .NET

| Feature | .NET | Node.js |
| --- | --- | --- |
| Exit code | `Cli.run{:fsharp}` and the others return it | `Cli.run{:fsharp}` and the others return `0` right away, and set `process.exitCode` when the handler is done |
| Ctrl+C in an asynchronous handler | Handled immediately | Handled the next time the handler waits for something |
| [Verification](verification.md) | On in a debug build, or if `EASYBUILD_CLI_VERIFY` is `1` or `true` | On if `EASYBUILD_CLI_VERIFY` is `1` or `true` |

## Custom runtime on Node.js

On Node.js, you can't block on the task that `Cli.runWith` returns. Set `process.exitCode` when it
completes instead:

```fsharp
open EasyBuild.Cli
open Fable.Core.JsInterop

[<EntryPoint>]
let main argv =
    let runtime =
        { CliRuntime.system () with
            ExitCodes = { ExitCodes.standard with UsageError = 64 }
        }

    task {
        let! code = Cli.runWith runtime argv handler cli
        emitJsStatement code "process.exitCode = $0"
    }
    |> ignore

    0
```
