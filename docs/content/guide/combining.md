---
title: Combining options
---

An `Args<'T>` can hold one option or several. Use `args { }` to combine them into a single value.

## args { }

Start with `let!`, then use `and!` for everything else:

```fsharp live collapse={26-31}
open EasyBuild.Cli

type BuildArgs =
    {
        Project: string
        Output: string option
        Release: bool
    }

let build =
    args {
        let! project = Argument.create "<PROJECT>" Value.file |> Argument.required
        and! output = CliOption.create "--output" Value.directory
        and! release = Flag.create "--release"

        return
            {
                Project = project
                Output = output
                Release = release
            }
    }

Cli.create "my-app"
|> Cli.withArgs build
|> Terminal.show
    [
        "App.fsproj --release"
        "App.fsproj --output dist"
        "--help"
    ]
```

By default, inside of `args { }`:

- an option is optional, like `--output`
- a flag is a `bool`, like `--release`
- an argument always needs a final function: `Argument.required`, `Argument.optional`, `Argument.defaultTo`, `Argument.many` or `Argument.atLeastOne`

You can only use one `let!`.

Use `Args.validate` when an option depends on another, as in
[Checking several options together](#checking-several-options-together).

## Args.map

`Args.map` changes the result. It's how a command becomes a case of your union:

```fsharp
CliOption.create "--port" Value.int
|> CliOption.defaultTo 8080
|> Args.map Serve
```

## Sharing options

An `Args<'T>` is a regular F# value, so two commands can use the same one:

```fsharp
let output =
    CliOption.create "--output" Value.directory
    |> CliOption.defaultTo "dist"

let build =
    args {
        let! project = Argument.create "<PROJECT>" Value.file |> Argument.required
        and! output = output
        return Build(project, output)
    }

let clean = output |> Args.map Clean
```

You can also use an `args { }` inside another one. Here, `search` gets `--min`, `--max` and their
[check](#checking-several-options-together) from `range`:

```fsharp live collapse={32-37}
open EasyBuild.Cli

let range =
    args {
        let! minimum = CliOption.create "--min" Value.int |> CliOption.defaultTo 0
        and! maximum = CliOption.create "--max" Value.int |> CliOption.defaultTo 100
        return minimum, maximum
    }
    |> Args.validate (fun (minimum, maximum) ->
        if minimum <= maximum then
            Ok(minimum, maximum)
        else
            Error "--min must not be larger than --max"
    )

let search =
    args {
        let! query = Argument.create "<QUERY>" Value.string |> Argument.required
        and! range = range
        and! verbose = Flag.create "--verbose"

        return
            {|
                Query = query
                Range = range
                Verbose = verbose
            |}
    }

Cli.create "my-app"
|> Cli.withCommands [ Command.create "search" search ]
|> Terminal.show
    [
        "search shoes --min 10"
        "search shoes --min 200"
        "search --help"
    ]
```

## Choosing between options

`Args.oneOf` takes a list of alternatives and expects exactly one of them:

```fsharp live collapse={23-29}
open EasyBuild.Cli

type Source =
    | Url of string
    | File of string

let source =
    Args.oneOf
        [
            CliOption.create "--url" Value.string
            |> CliOption.withHelp "Download from this URL"
            |> CliOption.required
            |> Args.map Url

            CliOption.create "--file" Value.file
            |> CliOption.withHelp "Read this file"
            |> CliOption.required
            |> Args.map File
        ]

Cli.create "my-app"
|> Cli.withArgs source
|> Terminal.show
    [
        "--file data.json"
        "--file data.json --url https://example.com"
        ""
        "--help"
    ]
```

When no alternative is on the command line,
[environment variables and configuration](options-and-arguments.md#environment-and-configuration) can
select one. Default values don't count.

When the user gives several alternatives, the error names one option the user gave from each. When
the user gives none, the error names the required options of each alternative.

## Optional groups

`Args.optional` is for options that only make sense together. The user gives all of them or none:

```fsharp live collapse={13-19}
open EasyBuild.Cli

let credentials =
    args {
        let! user = CliOption.create "--user" Value.string |> CliOption.required
        and! token = CliOption.create "--token" Value.string |> CliOption.required
        return user, token
    }
    |> Args.optional

Cli.create "my-app"
|> Cli.withArgs credentials
|> Terminal.show
    [
        "--user ada --token abc"
        "--user ada"
        ""
        "--help"
    ]
```

A value from an environment variable or the configuration counts as given. A default value doesn't.

### Optional alternatives

`Args.oneOf` expects exactly one alternative. With `Args.optional`, the user can also give none.

For example, a to-do app lists all the tasks, unless the user asks for the open or the finished ones:

| Command line | Result |
| --- | --- |
| `--open` | `Some Open{:fsharp}` |
| `--done` | `Some Done{:fsharp}` |
| Neither | `None` |
| Both | An error |

```fsharp live collapse={24-30}
open EasyBuild.Cli

type Filter =
    | Open
    | Done

let filter =
    Args.oneOf
        [
            Flag.create "--open"
            |> Flag.withHelp "Only the open tasks"
            |> Flag.bool
            |> Args.map (fun _ -> Open)

            Flag.create "--done"
            |> Flag.withHelp "Only the finished tasks"
            |> Flag.bool
            |> Args.map (fun _ -> Done)
        ]
    |> Args.optional

Cli.create "todo"
|> Cli.withArgs filter
|> Terminal.show
    [
        "--open"
        ""
        "--open --done"
        "--help"
    ]
```

## Checking several options together

`Args.validate` runs once every option has been parsed. It returns the result, or an error message.

`Args.tryMap` also runs once every option has been parsed. It returns a result of another type, or an
error message:

```fsharp live collapse={28-32}
open EasyBuild.Cli

type Range =
    {
        Minimum: int
        Maximum: int
    }

let range =
    args {
        let! minimum = CliOption.create "--min" Value.int |> CliOption.defaultTo 0
        and! maximum = CliOption.create "--max" Value.int |> CliOption.defaultTo 100
        return minimum, maximum
    }
    |> Args.tryMap (fun (minimum, maximum) ->
        if minimum <= maximum then
            Ok
                {
                    Minimum = minimum
                    Maximum = maximum
                }
        else
            Error "--min must not be larger than --max"
    )

Cli.create "my-app"
|> Cli.withArgs range
|> Terminal.show
    [
        "--min 10 --max 20"
        "--min 200"
    ]
```

To check a single option, use [`Value.validate`](values.md#restricting-a-value).

## Help sections

`Args.withHeading` moves a group of options to its own section of the help:

```fsharp
credentials |> Args.withHeading "Authentication"
```

```text
Authentication (all or none):
  --user <VALUE>
  --token <VALUE>
```

## Without args { }

`Args.succeed` and `Args.append` do the same job with pipes. The function receives the values in the
order you append them:

```fsharp
Args.succeed (fun project release -> Build(project, release))
|> Args.append (Argument.create "<PROJECT>" Value.file |> Argument.required)
|> Args.append (Flag.create "--release" |> Flag.bool)
```

There is also `Args.map2`, which combines two definitions.
