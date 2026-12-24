---
title: Help
---

The help is generated from your commands and options. 

Use the `withHelp` modifiers to add descriptions:

```fsharp live collapse={34-39}
open EasyBuild.Cli

type Level =
    | Debug
    | Release

let build =
    args {
        let! project =
            Argument.create "<PROJECT>" Value.file
            |> Argument.withHelp "Project file to build"
            |> Argument.required

        and! level =
            CliOption.create "--config" (Value.choice [ "debug", Debug; "release", Release ])
            |> CliOption.withShort 'c'
            |> CliOption.withHelp "Build configuration"
            |> CliOption.withEnvironmentVariable "MY_APP_CONFIG"
            |> CliOption.defaultTo Debug

        return project, level
    }

Cli.create "my-app"
|> Cli.withCommands
    [
        Command.create "build" build
        |> Command.withHelp
            """Build the project

The files are written to the dist directory. Run 'my-app clean' to remove them."""
        |> Command.withExample "my-app build src/App.fsproj -c release"
    ]
|> Terminal.show
    [
        "build --help"
        "build -h"
        "--help"
    ]
```

## Short and long help

| | `-h` | `--help` |
| --- | --- | --- |
| Descriptions | First paragraph | All the paragraphs |
| Default values | No | Yes |
| Environment variables | No | Yes |
| Examples | No | Yes |

Paragraphs are separated by an empty line.

## Notes in brackets

The help adds these notes to the descriptions:

| Note | Comes from |
| --- | --- |
| `[required]` | `CliOption.required{:fsharp}` or `CliOption.atLeastOne{:fsharp}` |
| `[default: 8080]` | `CliOption.defaultTo{:fsharp}`, `Flag.defaultTo{:fsharp}`, `Argument.defaultTo{:fsharp}` |
| `[env: MY_APP_PORT]` | `CliOption.withEnvironmentVariable{:fsharp}`, `Flag.withEnvironmentVariable{:fsharp}` |
| `[between 1 and 64]` | `Value.between{:fsharp}` |
| `[1 to 65535]` | `Value.withNote{:fsharp}` |
| `[possible values: debug, release]` | `Value.choice{:fsharp}` on an argument, or on an option whose placeholder does not list the values |
| `[default]` | `Command.asDefault{:fsharp}` |
| `[deprecated]` | `Command.deprecated{:fsharp}`, `CliOption.deprecated{:fsharp}`, `Flag.deprecated{:fsharp}` |

## Sections

[`Args.withHeading`](combining.md#help-sections) puts options in their own section. These functions
also create a section, and add a note to its heading:

| Note | Comes from |
| --- | --- |
| `(one of)` | `Args.oneOf{:fsharp}` |
| `(at most one of)` | `Args.optional{:fsharp}` around `Args.oneOf{:fsharp}` |
| `(all or none)` | `Args.optional{:fsharp}` |

When an alternative of `Args.oneOf` has more than one option, a blank line separates the alternatives.

These sections come after the `Options` section, in the order of the definition. The sections of
global options come after the `Global options` section.

## Custom help

`Help.page` returns the help of a command as a record. Use `Help.renderWith` to turn it into text, with a
style and a width:

```fsharp
Help.page cli HelpDetail.Short [ "test"; "dotnet" ]
|> Help.renderWith TextStyle.plain (Some 80)
```

| Style | Colors |
| --- | --- |
| `TextStyle.plain{:fsharp}` | None |
| `TextStyle.colored{:fsharp}` | The same as in the terminal |
