---
title: Options and arguments
---

Options, flags and arguments are defined the same way. Start with `create`, add details with
**modifiers**, and end with a **final function**, which sets the type of the result:

```fsharp
CliOption.create "--port" Value.int
|> CliOption.withShort 'p'
|> CliOption.withHelp "Port to listen on"
|> CliOption.defaultTo 8080 // Args<int>
```

You get an `Args<'T>`, which you can use as is or [combine with others](combining.md) in `args { }`.

## Options

An option has a name and a [value](values.md).

```fsharp live collapse={26-32}
open EasyBuild.Cli

let options =
    args {
        let! config = CliOption.create "--config" Value.file |> CliOption.required
        and! output = CliOption.create "--output" Value.directory |> CliOption.optional

        and! port =
            CliOption.create "--port" Value.int
            |> CliOption.withShort 'p'
            |> CliOption.defaultTo 8080

        and! defines = CliOption.create "--define" Value.string |> CliOption.many

        return
            {|
                Config = config
                Output = output
                Port = port
                Defines = defines
            |}
    }

Cli.create "my-app"
|> Cli.withArgs options
|> Terminal.show
    [
        "--config app.json -p 3000"
        "--config app.json --define A --define B"
        "--port abc"
        "--help"
    ]
```

### Modifiers

Add details to the definition of an option with these modifiers:

| Function | Effect |
| --- | --- |
| `CliOption.withShort 'p'{:fsharp}` | Accepts `-p` too |
| `CliOption.withAlias "--listen"{:fsharp}` | Accepts another long name |
| `CliOption.withHelp "Port to listen on"{:fsharp}` | Sets the description shown in the help |
| `CliOption.withPlaceholder "<PORT>"{:fsharp}` | Sets the name of the value in the help and in error messages |
| `CliOption.withImplicitValue "beta"{:fsharp}` | Accepts the option without a value, which then gives `beta` |
| `CliOption.withEnvironmentVariable "MY_APP_PORT"{:fsharp}` | Falls back to an [environment variable](#environment-and-configuration) |
| `CliOption.withConfigurationKey "port"{:fsharp}` | Falls back to your [configuration](#environment-and-configuration) |
| `CliOption.hidden{:fsharp}` | Leaves the option out of the help and the completion. The user can still pass it. |
| `CliOption.deprecated "Use '--listen' instead"{:fsharp}` | Prints a warning when the option is on the command line |

### Final functions

End the definition of an option with one of these functions:

| Function | Result | When the option is missing |
| --- | --- | --- |
| `CliOption.required{:fsharp}` | `'T{:fsharp}` | An error |
| `CliOption.optional{:fsharp}` | `'T option{:fsharp}` | `None` |
| `CliOption.defaultTo value{:fsharp}` | `'T{:fsharp}` | `value` |
| `CliOption.many{:fsharp}` | `'T list{:fsharp}` | `[]{:fsharp}` |
| `CliOption.atLeastOne{:fsharp}` | `'T list{:fsharp}` | An error |
| [`CliOption.rest{:fsharp}`](#forwarding-a-command-line) | `'T list{:fsharp}` | `[]{:fsharp}` |

`CliOption.many` and `CliOption.atLeastOne` let the user repeat the option. With `required`, `optional`
and `defaultTo`, giving it twice is an error.

### Implicit value

`CliOption.withImplicitValue` lets the user write the option without a value:

```fsharp live
open EasyBuild.Cli

let preRelease =
    CliOption.create "--pre-release" Value.string
    |> CliOption.withPlaceholder "<PREFIX>"
    |> CliOption.withShort 'p'
    |> CliOption.withHelp "Make a pre-release version"
    |> CliOption.withImplicitValue "beta"
    |> CliOption.optional

Cli.create "release"
|> Cli.withArgs preRelease
|> Terminal.show
    [
        ""
        "--pre-release"
        "--pre-release=alpha"
        "-palpha"
        "--help"
    ]
```

| The user types | Value |
| --- | --- |
| Nothing | `None` |
| `--pre-release` or `-p` | `Some "beta"` |
| `--pre-release=alpha` or `-palpha` | `Some "alpha"` |

The option takes another value only after `=`, or attached to its short name. In
`--pre-release alpha`, `alpha` is an argument.

## Flags

A flag has no value, it's either on the command line or not.

```fsharp live collapse={19-24}
open EasyBuild.Cli

let flags =
    args {
        let! watch = Flag.create "--watch" |> Flag.bool
        and! color = Flag.create "--color" |> Flag.withNegation |> Flag.defaultTo true
        and! verbosity = Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.count

        return
            {|
                Watch = watch
                Color = color
                Verbosity = verbosity
            |}
    }

Cli.create "my-app"
|> Cli.withArgs flags
|> Terminal.show
    [
        "--watch --no-color -vvv"
        ""
        "--help"
    ]
```

### Modifiers

Add details to the definition of a flag with these modifiers:

| Function | Effect |
| --- | --- |
| `Flag.withShort 'w'{:fsharp}` | Accepts `-w` too |
| `Flag.withAlias "--reload"{:fsharp}` | Accepts another long name |
| `Flag.withNegation{:fsharp}` | Accepts the name with `--no-` in front, which turns the flag off |
| `Flag.withHelp "Watch the files"{:fsharp}` | Sets the description shown in the help |
| `Flag.withEnvironmentVariable "MY_APP_WATCH"{:fsharp}` | Falls back to an [environment variable](#environment-and-configuration) |
| `Flag.withConfigurationKey "watch"{:fsharp}` | Falls back to your [configuration](#environment-and-configuration) |
| `Flag.hidden{:fsharp}` | Leaves the flag out of the help and the completion. The user can still pass it. |
| `Flag.deprecated "Use '--silent' instead"{:fsharp}` | Prints a warning when the flag is on the command line |

### Final functions

End the definition of a flag with one of these functions:

| Function | Result | Value |
| --- | --- | --- |
| `Flag.bool{:fsharp}` | `bool` | `true{:fsharp}` if the flag is there |
| `Flag.defaultTo true{:fsharp}` | `bool` | `true{:fsharp}` unless the user turns it off with `--no-` (`Flag.withNegation{:fsharp}`), the environment variable or the configuration key |
| `Flag.count{:fsharp}` | `int` | How many times the flag is there |
| [`Flag.rest "<ARGS>"{:fsharp}`](#forwarding-a-command-line) | `string list option` | Everything after the flag |

## Arguments

An argument has no name on the command line. The first value goes to the first argument you defined,
and so on.

```fsharp live collapse={20-26}
open EasyBuild.Cli

let copy =
    args {
        let! target =
            Argument.create "<TARGET>" Value.directory
            |> Argument.withHelp "Where to copy the files"
            |> Argument.required

        and! files =
            Argument.create "<FILES>" Value.file
            |> Argument.withHelp "Files to copy"
            |> Argument.many

        return target, files
    }

Cli.create "copy"
|> Cli.withArgs copy
|> Terminal.show
    [
        "dist README.md App.fsproj"
        "dist"
        ""
        "--help"
    ]
```

### Modifiers

Add details to the definition of an argument with this modifier:

| Function | Effect |
| --- | --- |
| `Argument.withHelp "Files to copy"{:fsharp}` | Sets the description shown in the help |

### Final functions

End the definition of an argument with one of these functions:

| Function | Result | When the argument is missing |
| --- | --- | --- |
| `Argument.required{:fsharp}` | `'T{:fsharp}` | An error |
| `Argument.optional{:fsharp}` | `'T option{:fsharp}` | `None` |
| `Argument.defaultTo value{:fsharp}` | `'T{:fsharp}` | `value` |
| `Argument.many{:fsharp}` | `'T list{:fsharp}` | `[]{:fsharp}` |
| `Argument.atLeastOne{:fsharp}` | `'T list{:fsharp}` | An error |

Define the required arguments first. `Argument.many` and `Argument.atLeastOne` take all the values that
are left, so they have to be the last argument.

## Forwarding a command line

Some CLIs run another program and pass arguments to it. `Args.rest` collects the values that no
argument has taken:

```fsharp live collapse={19-24}
open EasyBuild.Cli

let run =
    args {
        let! project = Argument.create "<PROJECT>" Value.file |> Argument.required
        and! watch = Flag.create "--watch"
        and! forwarded = Args.rest "<ARGS>"

        return
            {|
                Project = project
                Watch = watch
                Forwarded = forwarded
            |}
    }

Cli.create "my-app"
|> Cli.withArgs run
|> Terminal.show
    [
        "App.fsproj --watch -- --port 80"
        "App.fsproj --port 80"
        "--help"
    ]
```

The user writes `--` before the arguments to forward. Without it, those that start with `-` are parsed as
your options.

There are two ways to do without the `--`:

- [`Command.stopParsingAtFirstPositional`](commands.md#command-modifiers) forwards
  everything after the first positional value, as in `my-app exec node --version`.
- `CliOption.rest` and `Flag.rest` forward everything after an option or a flag, as in
  `my-app --run node --version`. `CliOption.rest` needs at least one value.

For example, this CLI has an `exec` command that runs another program:

```fsharp live collapse={24-30}
open EasyBuild.Cli

let exec =
    args {
        let! watch = Flag.create "--watch" |> Flag.bool
        and! program = Argument.create "<PROGRAM>" Value.string |> Argument.required
        and! forwarded = Args.rest "<ARGS>"

        return
            {|
                Watch = watch
                Program = program
                Forwarded = forwarded
            |}
    }

Cli.create "my-app"
|> Cli.withCommands
    [
        Command.create "exec" exec
        |> Command.withHelp "Run a program"
        |> Command.stopParsingAtFirstPositional
    ]
|> Terminal.show
    [
        "exec --watch node app.js --port 80"
        "exec node app.js --watch"
        "exec"
        "exec --help"
    ]
```

The user writes your own options before the program. In the second command line, `--watch` is forwarded
to `node`.

With `CliOption.rest` or `Flag.rest`, forwarding starts after that option or flag instead:

```fsharp live collapse={19-26}
open EasyBuild.Cli

let watch =
    args {
        let! port = CliOption.create "--port" Value.int |> CliOption.defaultTo 8080
        and! run = CliOption.create "--run" Value.string |> CliOption.rest
        and! test = Flag.create "--test" |> Flag.rest "<ARGS>"

        return
            {|
                Port = port
                Run = run
                Test = test
            |}
    }

Cli.create "my-app"
|> Cli.withArgs watch
|> Terminal.show
    [
        "--port 3000 --run node app.js --watch"
        "--test --filter Fast"
        "--test"
        "--run"
        "--help"
    ]
```

`CliOption.rest` returns `[]` when the option isn't given, and errors when it has no value.
`Flag.rest` returns `None` when the flag isn't given, and `Some []` when nothing follows it.

## Environment and configuration

An option that isn't on the command line can get its value from an environment variable or from your
configuration. The first of these that has a value is used:

1. The command line
2. The environment variable
3. The configuration
4. The default value

```fsharp live collapse={23-30}
open EasyBuild.Cli

let options =
    args {
        let! port =
            CliOption.create "--port" Value.int
            |> CliOption.withEnvironmentVariable "MY_APP_PORT"
            |> CliOption.defaultTo 8080

        and! host =
            CliOption.create "--host" Value.string
            |> CliOption.withConfigurationKey "host"
            |> CliOption.defaultTo "localhost"

        return port, host
    }

let settings = Map [ "host", "example.com" ]

Cli.create "my-app"
|> Cli.withArgs options
|> Cli.withConfiguration settings.TryFind
|> Terminal.showWithEnvironment
    [ "MY_APP_PORT", "9000" ]
    [
        ""
        "--port 80"
        "--host 127.0.0.1"
        "--help"
    ]
```

EasyBuild.Cli doesn't read configuration files. You provide a function to `Cli.withConfiguration`, which
receives a key and returns its value, or `None`.

A flag accepts these case-insensitive values from the environment and the configuration:

| Value | Effect |
| --- | --- |
| `true`, `1`, `yes`, `on` | Turns the flag on |
| `false`, `0`, `no`, `off`, or an empty value | Turns the flag off |

A `Flag.count` takes a number instead.
