---
title: Running a CLI
---

`Cli.run` connects your CLI to the terminal. It reads the command line, prints the help and the errors,
and calls your function when there is something to run.

```fsharp
[<EntryPoint>]
let main argv =
    cli
    |> Cli.run
        argv
        (fun globals command ->
            match command with
            | Build args -> Build.run globals args
            | Serve port -> Serve.run globals port
        )
```

This function is the handler. It receives the [global options](commands.md#global-options) and the
command, and returns the exit code. If you have no global options, replace `globals` with `_`.

## Asynchronous handlers

The function to call depends on what your handler returns:

| Function | Handler |
| --- | --- |
| `Cli.run{:fsharp}` | `fun globals command -> int{:fsharp}` |
| `Cli.runTask{:fsharp}` | `fun globals command cancellationToken -> Task<int>{:fsharp}` |
| `Cli.runAsync{:fsharp}` | `fun globals command -> Async<int>{:fsharp}` |

For example, with a `Task`:

```fsharp
cli
|> Cli.runTask
    argv
    (fun _ command cancellationToken ->
        task {
            do! Task.Delay(TimeSpan.FromMinutes 1.0, cancellationToken)
            return 0
        }
    )
```

## Ctrl+C

| Function | When the user presses Ctrl+C |
| --- | --- |
| `Cli.run{:fsharp}` | Stops immediately |
| `Cli.runTask{:fsharp}`, `Cli.runAsync{:fsharp}`, `Cli.runHandlers{:fsharp}` | Cancels your handler, and waits up to 5 seconds for it to finish |
| `Cli.runWith{:fsharp}` | Leaves it to you |

Pressing Ctrl+C again stops the CLI without waiting.

## One handler per command

If you keep each command in its own file, attach its handler there with `Command.handle`, and start the
CLI with `Cli.runHandlers`. You don't need a union, or `Command.map`:

```fsharp
let build =
    Command.create "build" buildArgs
    |> Command.handle (fun (globals: unit) args cancellationToken ->
        task {
            printfn $"Building {args.Project}"
            return 0
        }
    )

let cli =
    Cli.create "my-app"
    |> Cli.withCommands [ build; serve ]

[<EntryPoint>]
let main argv = cli |> Cli.runHandlers argv
```

The first parameter needs a type annotation: the type of your global options, or `unit` if you have none.

## Exit codes

The CLI exits with the number your handler returns, except in these cases:

| Code | Meaning |
| --- | --- |
| 0 | Help, version or completion was printed |
| 1 | The handler raised an exception, or the [definition has a mistake](verification.md) |
| 2 | The command line is wrong |
| 130 | The user pressed Ctrl+C, even if the handler then raised an exception |

If your handler raises an exception, the CLI prints its message. A debug build, or a run with the
`EASYBUILD_CLI_VERIFY` environment variable set to `1` or `true`, also prints the stack trace.

## Colors and width

Help and errors are in color, unless:

- the output is redirected
- `NO_COLOR` is set
- `TERM` is `dumb`

The help wraps to the width of the terminal. Set `COLUMNS` to choose another width.

## Customizing

`Cli.runWith` takes a `CliRuntime`, which has these fields:

| Field | Type | Purpose |
| --- | --- | --- |
| `Environment` | `string -> string option` | Reads an environment variable |
| `Out` | `string -> unit` | Prints help, version and completion |
| `Error` | `string -> unit` | Prints errors and warnings |
| `OutStyle` | `TextStyle` | Colors of `Out` |
| `ErrorStyle` | `TextStyle` | Colors of `Error` |
| `OutIsTerminal` | `bool` | Whether `Out` is a terminal. `completion` then prints how to load and install the script to `Error` |
| `Width` | `int option` | Width of the help, `None` to never wrap |
| `Verify` | `bool` | Whether to [check the definition](verification.md) first |
| `ShowExceptionDetails` | `bool` | Whether an exception prints its stack trace, not only its message |
| `ExitCodes` | `ExitCodes` | The exit codes |
| `CancellationToken` | `CancellationToken` | The token passed to the handler |

Start from `CliRuntime.system ()` and replace the fields you need:

```fsharp
let runtime =
    { CliRuntime.system () with
        ExitCodes =
            { ExitCodes.standard with
                UsageError = 64
            }
    }

[<EntryPoint>]
let main argv =
    (Cli.runWith runtime argv handler cli).GetAwaiter().GetResult()
```

The handler is the same as for `Cli.runTask`.

:::info
`Cli.runWith` leaves Ctrl+C and Node.js exit-code handling to you: pass your own
`CancellationToken` in `CliRuntime`, and on [Node.js](javascript.md), set `process.exitCode` from
the returned task.
:::

## Only parsing

If you only need to parse a command line, call `Cli.parse`. It also works in a browser.

`Cli.parse` prints nothing. You handle each result yourself. `CliResult.Parsed` also gives the
deprecation warnings of the command line:

```fsharp live tab=console
open EasyBuild.Cli

let cli =
    Cli.create "greet"
    |> Cli.withArgs (Argument.create "<NAME>" Value.string |> Argument.required)

let environment (_: string) : string option = None

let parse arguments =
    match Cli.parse environment arguments cli with
    | Ok(CliResult.Parsed(_, name, warnings)) ->
        for message in warnings do
            eprintfn "%s" (Report.warning TextStyle.plain message)

        printfn "Hello %s" name
    | Ok(CliResult.ShowHelp(path, detail)) ->
        Help.page cli detail path |> Help.render |> printfn "%s"
    | Ok(CliResult.ShowVersion version) -> printfn "%s" version
    | Ok(CliResult.ShowCompletionScript(shell, name)) ->
        Completion.script shell name |> printfn "%s"
    | Ok(CliResult.Complete words) ->
        Completion.answer cli words |> printfn "%s"
    | Error errors -> Report.create cli arguments errors |> Report.render |> printfn "%s"

parse [ "Ada" ]
parse []
```

## Native AOT

EasyBuild.Cli uses no reflection and is trimming-safe, so you can publish your CLI as a Native AOT
binary:

```bash frame=terminal
dotnet publish -p:PublishAot=true --use-current-runtime
```

If your project enables `TreatWarningsAsErrors`, add `-p:WarningsNotAsErrors="IL2104;IL3053"` (or
`IL2104%3BIL3053` when passing MSBuild properties unquoted): `FSharp.Core` emits those two summary
warnings on every F# Native AOT build.
