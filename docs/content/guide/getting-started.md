---
title: Getting started
---

EasyBuild.Cli is an F# library for writing command line applications.

You describe your commands and options once. The parser, the help, the error messages and the shell
completion all come from that description.

## Your first CLI

Press **Run**. A terminal opens under the code: click one of the examples, or type your own command
line.

```fsharp live
open EasyBuild.Cli

let greet =
    args {
        let! name = Argument.create "<NAME>" Value.string |> Argument.required
        and! times = CliOption.create "--times" Value.int |> CliOption.defaultTo 1
        and! shout = Flag.create "--shout"
        return name, times, shout
    }

Cli.create "greet"
|> Cli.withArgs greet
|> Terminal.show
    [
        "Ada --times 3 --shout"
        "Ada"
        "--help"
        "Ada --shuot"
    ]
```

This CLI reads the three kinds of input you can define:

- `<NAME>` is an **argument**, identified by its position
- `--times` is an **option**, which takes a value
- `--shout` is a **flag**, which is either there or not

`args { }` puts them together, with `let!` for the first one and `and!` for the others.

You can edit the code. Try adding `|> CliOption.withShort 'n'` before `|> CliOption.defaultTo 1`,
then run `Ada -n 3`.

:::info
`Terminal.show` only exists on this website. It shows the value that your program would receive.
:::

## Adding commands

Most CLIs have several commands, like `dotnet build` and `dotnet test`. Give each one a name with
`Command.create`, and use a union to tell them apart:

```fsharp live
open EasyBuild.Cli

type Command =
    | Build of project: string * release: bool
    | Serve of port: int

let build =
    args {
        let! project =
            Argument.create "<PROJECT>" Value.file
            |> Argument.withHelp "Project file to build"
            |> Argument.required

        and! release = Flag.create "--release" |> Flag.withHelp "Build in release mode"

        return Build(project, release)
    }

let serve =
    CliOption.create "--port" Value.int
    |> CliOption.withShort 'p'
    |> CliOption.withHelp "Port to listen on"
    |> CliOption.defaultTo 8080
    |> Args.map Serve

let cli =
    Cli.create "my-app"
    |> Cli.withVersion "1.0.0"
    |> Cli.withHelp "Build and serve the project"
    |> Cli.withCommands
        [
            Command.create "build" build |> Command.withHelp "Build the project"
            Command.create "serve" serve |> Command.withHelp "Serve the project"
        ]

cli
|> Terminal.show
    [
        "build App.fsproj --release"
        "serve -p 3000"
        "--help"
        "serve --help"
        "biuld"
    ]
```

The `completion` command in the help is there for [shell completion](completion.md).

## In your project

You need the [.NET SDK](https://dotnet.microsoft.com/download) 10. Create a console application and
add the package:

```bash frame=terminal
dotnet new console -lang F# -n MyApp
cd MyApp
dotnet add package EasyBuild.Cli
```

Copy the code above into `Program.fs`, and replace the `Terminal.show` part with an entry point:

```fsharp title="Program.fs"
[<EntryPoint>]
let main argv =
    cli
    |> Cli.run
        argv
        (fun _ command ->
            match command with
            | Build(project, release) ->
                printfn $"Building {project}, release: {release}"
                0
            | Serve port ->
                printfn $"Serving on port {port}"
                0
        )
```

The `_` is for [global options](commands.md#global-options), which this CLI doesn't have. The number at the
end of each case is the exit code.

Now run it:

```bash frame=terminal
dotnet run -- build App.fsproj --release
```

```text
Building App.fsproj, release: True
```
