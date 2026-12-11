---
title: Recipes
---

Common patterns built from the standard functions.

## Verbosity levels

Map `Flag.count` to a union so `-v`, `-vv` and `-vvv` select increasing log levels:

```fsharp live collapse={23-29}
open EasyBuild.Cli

type LogLevel =
    | Normal
    | Info
    | Debug
    | Trace

let logLevel =
    Flag.create "--verbose"
    |> Flag.withShort 'v'
    |> Flag.withHelp "Increase log verbosity (-v, -vv, -vvv)"
    |> Flag.count
    |> Args.map (function
        | 0 -> Normal
        | 1 -> Info
        | 2 -> Debug
        | _ -> Trace
    )

Cli.create "my-app"
|> Cli.withArgs logLevel
|> Terminal.show
    [
        ""
        "-v"
        "-vv"
        "-vvv"
    ]
```

## Reading a configuration file

`Cli.withConfiguration` takes a lookup function `string -> string option`. Read your file into a
`Map<string, string>` and pass its `TryFind` method.

With a flat JSON file like `{"host": "0.0.0.0", "port": 3000, "watch": true}`:

```fsharp
open System.IO
open System.Text.Json
open EasyBuild.Cli

let loadJsonConfig (path: string) : Map<string, string> =
    if not (File.Exists path) then
        Map.empty
    else
        use document = JsonDocument.Parse(File.ReadAllText path)

        document.RootElement.EnumerateObject()
        |> Seq.choose (fun property ->
            match property.Value.ValueKind with
            | JsonValueKind.String -> Some(property.Name, property.Value.GetString())
            | JsonValueKind.Number
            | JsonValueKind.True
            | JsonValueKind.False -> Some(property.Name, property.Value.GetRawText())
            | _ -> None
        )
        |> Map.ofSeq
```

Or with a `key=value` file (ignoring blank lines and `#` comments):

```fsharp
let loadKeyValueConfig (path: string) : Map<string, string> =
    if not (File.Exists path) then
        Map.empty
    else
        File.ReadAllLines path
        |> Seq.choose (fun line ->
            let line = line.Trim()

            if line = "" || line.StartsWith '#' then
                None
            else
                match line.IndexOf '=' with
                | index when index > 0 ->
                    Some(line.Substring(0, index).Trim(), line.Substring(index + 1).Trim())
                | _ -> None
        )
        |> Map.ofSeq
```

Wire the map into your CLI with `Cli.withConfiguration`. Command-line arguments and environment
variables still take [precedence](options-and-arguments.md#environment-and-configuration):

```fsharp
let options =
    args {
        let! host =
            CliOption.create "--host" Value.string
            |> CliOption.withConfigurationKey "host"
            |> CliOption.defaultTo "localhost"

        and! port =
            CliOption.create "--port" Value.int
            |> CliOption.withConfigurationKey "port"
            |> CliOption.defaultTo 8080

        and! watch = Flag.create "--watch" |> Flag.withConfigurationKey "watch"
        return host, port, watch
    }

let configuration = loadJsonConfig "my-app.json"

let cli =
    Cli.create "my-app"
    |> Cli.withArgs options
    |> Cli.withConfiguration configuration.TryFind
```

## A `--dry-run` global flag

Define `--dry-run` as a [global option](commands.md#global-options) so every command accepts it
before or after the command name:

```fsharp live collapse={22-27}
open EasyBuild.Cli

type Globals = { DryRun: bool }

let globals =
    args {
        let! dryRun =
            Flag.create "--dry-run"
            |> Flag.withShort 'n'
            |> Flag.withHelp "Print what would run without making changes"

        return { DryRun = dryRun }
    }

Cli.create "my-app"
|> Cli.withGlobals globals
|> Cli.withCommands
    [
        Command.create "clean" (Args.succeed "clean") |> Command.withHelp "Delete build output"
        Command.create "deploy" (Args.succeed "deploy") |> Command.withHelp "Deploy the app"
    ]
|> Terminal.show
    [
        "deploy --dry-run"
        "-n clean"
        "deploy --help"
    ]
```

Check `globals.DryRun` inside your handler before performing side effects:

```fsharp
let run (globals: Globals) command =
    if globals.DryRun then
        printfn $"[dry-run] Would run {command}"
        0
    else
        execute command
```

## Splitting commands across files

Keep each command's options and handler together in its own file with
[`Command.handle`](running.md#one-handler-per-command), then list the commands in `Program.fs`:

```fsharp title="Globals.fs"
module MyApp.Globals

open EasyBuild.Cli

type Globals = { DryRun: bool }

let options =
    args {
        let! dryRun = Flag.create "--dry-run" |> Flag.withShort 'n'
        return { DryRun = dryRun }
    }
```

```fsharp title="Commands/Build.fs"
module MyApp.Commands.Build

open EasyBuild.Cli
open MyApp.Globals

let private buildArgs =
    args {
        let! project = Argument.create "<PROJECT>" Value.file |> Argument.required
        and! release = Flag.create "--release"
        return {| Project = project; Release = release |}
    }

let command =
    Command.create "build" buildArgs
    |> Command.withHelp "Build the project"
    |> Command.handle (fun (globals: Globals) args cancellationToken ->
        task {
            if globals.DryRun then
                printfn $"[dry-run] Build {args.Project} (release: {args.Release})"
            else
                printfn $"Building {args.Project}"

            return 0
        }
    )
```

```fsharp title="Program.fs"
open EasyBuild.Cli
open MyApp

[<EntryPoint>]
let main argv =
    Cli.create "my-app"
    |> Cli.withGlobals Globals.options
    |> Cli.withCommands
        [
            Commands.Build.command
            Commands.Clean.command
        ]
    |> Cli.runHandlers argv
```

If you prefer a central union over `Command.handle`, have each file expose a `Command<'T>` (or an
`Args<'T>`) and wrap it with `Command.map` in `Program.fs`.
