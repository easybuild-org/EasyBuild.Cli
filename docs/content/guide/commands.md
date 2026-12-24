---
title: Commands
---

A command is a name with its own options, like `my-app build`. 

Commands can be nested, like `my-app test dotnet`.

```fsharp live collapse={26-32}
open EasyBuild.Cli

type Test =
    | DotNet of watch: bool
    | JavaScript

type Command =
    | Build
    | Test of Test

let test =
    Command.group
        "test"
        [
            Command.create "dotnet" (Flag.create "--watch" |> Flag.bool |> Args.map DotNet)
            Command.create "javascript" (Args.succeed JavaScript) |> Command.withAlias "js"
        ]
    |> Command.withHelp "Run the tests"

Cli.create "my-app"
|> Cli.withCommands
    [
        Command.create "build" (Args.succeed Build) |> Command.withHelp "Build the project"
        test |> Command.map Test
    ]
|> Terminal.show
    [
        "test dotnet --watch"
        "test js"
        "test"
        "--help"
    ]
```

- `Command.create` takes a name and an `Args<'T>`. Use `Args.succeed` for a command without options.
- `Command.group` takes a name and a list of commands. A group called on its own shows its help.
- `Command.map` changes the result. All the commands of a list must return the same type, so use it to wrap
  them in the cases of your union.

## Global options

Global options work with all your commands. They can be written before or after the command name:

```fsharp live collapse={16-21}
open EasyBuild.Cli

let verbosity =
    Flag.create "--verbose"
    |> Flag.withShort 'v'
    |> Flag.withHelp "Show more output"
    |> Flag.count

Cli.create "my-app"
|> Cli.withCommands
    [
        Command.create "build" (Args.succeed "build")
        Command.create "test" (Args.succeed "test")
    ]
|> Cli.withGlobals verbosity
|> Terminal.show
    [
        "-vv build"
        "test -v"
        "build --help"
    ]
```

Your handler receives them as its [first argument](running.md). They can't include positional
arguments.

## Default command

A CLI or a group can have a default command, which runs when the user doesn't name one. Use
`Command.asDefault` to choose it:

```fsharp live collapse={15-21}
open EasyBuild.Cli

type Command =
    | Serve of port: int
    | Clean

let serve = CliOption.create "--port" Value.int |> CliOption.defaultTo 8080 |> Args.map Serve

Cli.create "my-app"
|> Cli.withCommands
    [
        Command.create "serve" serve |> Command.asDefault
        Command.create "clean" (Args.succeed Clean)
    ]
|> Terminal.show
    [
        ""
        "--port 3000"
        "clean"
        "--help"
    ]
```

An option before a command name doesn't select the default command. The command named after it runs.

## Command modifiers

Add details to the definition of a command with these modifiers:

| Function | Effect |
| --- | --- |
| `Command.withHelp "Build the project"{:fsharp}` | Sets the description shown in the [help](help.md#short-and-long-help) |
| `Command.withExample "my-app build App.fsproj"{:fsharp}` | Adds a command line to the `Examples` section of `--help`. You can call it several times. |
| `Command.withAlias "b"{:fsharp}` | Accepts another name |
| `Command.hidden{:fsharp}` | Leaves the command out of the help and the completion. It still runs. |
| `Command.deprecated "Use 'test' instead"{:fsharp}` | Prints a warning when the command runs |
| `Command.asDefault{:fsharp}` | Makes it the [default command](#default-command) |
| `Command.stopParsingAtFirstPositional{:fsharp}` | [Forwards](options-and-arguments.md#forwarding-a-command-line) everything after the first positional value |

A deprecated command prints its message before it runs:

```fsharp
Command.create "jest" jest
|> Command.deprecated "Use 'test javascript' instead"
```

```text
warning: 'my-app jest' is deprecated: Use 'test javascript' instead
```

## CLI modifiers

Add details to the definition of a CLI with these modifiers:

| Function | Effect |
| --- | --- |
| `Cli.withHelp "Build tools"{:fsharp}` | Sets the description at the top of the help |
| `Cli.withVersion "1.0.0"{:fsharp}` | Adds a `--version` option that prints this text |
| `Cli.withHelpCommand{:fsharp}` | Adds a `help` command: `my-app help build` does the same as `my-app build --help` |
| `Cli.withGlobals globals{:fsharp}` | Adds [global options](#global-options) |
| `Cli.withConfiguration find{:fsharp}` | Reads option values from your [configuration](options-and-arguments.md#environment-and-configuration) |

## Reserved names

Every CLI has a [`completion`](completion.md) command, and a hidden `__complete` command. You can't
use these names for your own top-level commands, nor `help` if you use `Cli.withHelpCommand`.

In a CLI without commands, the user can still pass these words as values by writing `--` first:
`my-app -- completion`.
