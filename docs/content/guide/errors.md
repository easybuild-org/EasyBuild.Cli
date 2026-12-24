---
title: Errors
---

If the command line is invalid, the CLI prints all the errors, with the part that caused them. If a name is
misspelled, it suggests the closest one.

When the word after an unknown option could be its value, the CLI only reports errors that are true
either way.

For example, `build --jobs lots --verbsoe` has three mistakes:

```fsharp live collapse={13-19}
open EasyBuild.Cli

let build =
    args {
        let! project = Argument.create "<PROJECT>" Value.file |> Argument.required
        and! jobs = CliOption.create "--jobs" Value.int |> CliOption.optional
        and! verbose = Flag.create "--verbose"
        return project, jobs, verbose
    }

Cli.create "my-app"
|> Cli.withCommands [ Command.create "build" build ]
|> Terminal.show
    [
        "build --jobs lots --verbsoe"
        "biuld"
        "build App.fsproj --jobs"
        "build App.fsproj --verbose=yes"
    ]
```

If the value comes from an environment variable or the configuration, the message says so:

```text
error: --port: 'lots' is not an integer (from environment variable MY_APP_PORT)
```

## Messages

Each mistake has its own message:

| Mistake | Message |
| --- | --- |
| Unknown option | `unknown option '--verbsoe'` |
| Unknown command | `unknown command 'biuld'` |
| Missing command | `expected a command` |
| Too many arguments | `unexpected argument 'extra'` |
| Missing option | `missing required option --token <VALUE>` |
| Missing option with an environment variable | `missing required option --token <VALUE> (or set MY_APP_TOKEN)` |
| Missing option with a configuration key | `missing required option --token <VALUE> (or set configuration key auth.token)` |
| Missing option with both | `missing required option --token <VALUE> (or set MY_APP_TOKEN or configuration key auth.token)` |
| Missing argument | `missing required argument <PROJECT>` |
| Missing value | `option --port needs a value <INTEGER>` |
| Invalid value | `--port: 'lots' is not an integer` |
| Option given twice | `--port can only be given once` |
| Value given to a flag | `option --verbose does not take a value` |
| None of the `Args.oneOf{:fsharp}` | `expected one of: --url, --file` |
| Several of the `Args.oneOf{:fsharp}` | `--url cannot be used with --file` |

You can write some of them yourself:

- the text after `--port:` comes from the [value](values.md#your-own-values)
- [`Args.validate` and `Args.tryMap`](combining.md#checking-several-options-together) set the whole
  message

A control character in a message, other than a line break, is written as an escape, for example
`\x1b`.

To print the errors yourself, see [Only parsing](running.md#only-parsing).
