---
title: Verification
---

Some mistakes can't be caught by the compiler, like two options with the same name. `Cli.verify` finds them:

```fsharp live tab=console
open EasyBuild.Cli

let options =
    args {
        let! port = CliOption.create "--port" Value.int |> CliOption.withShort 'p'
        and! project = CliOption.create "--project" Value.file |> CliOption.withShort 'p'
        and! jobs = CliOption.create "--jobs" (Value.int |> Value.between 10 1)
        return port, project, jobs
    }

let cli = Cli.create "my-app" |> Cli.withArgs options

for problem in Cli.verify cli do
    printfn "%s" (CliProblem.message "my-app" problem)
```

## When it runs

`Cli.run` and the other [run functions](running.md) call `Cli.verify` for you. If there is a mistake, the
CLI prints it and doesn't start.

| Build | When the definition is checked |
| --- | --- |
| Debug | Always |
| Release | If the `EASYBUILD_CLI_VERIFY` environment variable is `1` or `true` |

You can also call it [in your tests](testing.md#checking-the-definition).

## What it finds

`Cli.verify` returns these problems:

| Problem | Message |
| --- | --- |
| `DuplicateOption` | `option --port is defined more than once` |
| `DuplicateShortOption` | `short option -p is defined more than once` |
| `ReservedOption` | `option --help is reserved by the CLI` |
| `InvalidOptionName` | `option name 'port' is invalid, a long name starts with -- and contains no space or =, and a short name is not -` |
| `UnreachableOption` | `option --no-color hides the negation of --color` |
| `UnnegatableDefaultTrue` | `flag --color defaults to true without Flag.withNegation, so the user cannot turn it off` |
| `DuplicateArgument` | `argument <FILE> is defined more than once` |
| `InvalidArgumentName` | `argument name '' is invalid, a name is not blank` |
| `RequiredAfterOptional` | `required argument <OUTPUT> comes after an optional one` |
| `NotLast` | `<FILES> takes the remaining values, so it must be the last argument` |
| `GlobalArgument` | `global options cannot have the positional argument <FILE>` |
| `InvalidCliName` | `program name '' is invalid, a name is not blank` |
| `DuplicateCommand` | `command name or alias 'build' is used more than once` |
| `InvalidCommandName` | `command name '-x' is invalid, a name is not blank, does not start with - and contains no space` |
| `ReservedCommand` | `command name 'completion' is reserved by the CLI` |
| `EmptyGroup` | `the group has no commands` |
| `MultipleDefaultCommands` | `only one command can be the default, but 'build', 'test' are` |
| `InvalidValue` | `--jobs: the minimum 10 is larger than the maximum 1` |
