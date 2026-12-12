---
title: Parsing rules
---

The command line follows the [POSIX](https://pubs.opengroup.org/onlinepubs/9699919799/basedefs/V1_chap12.html)
and [GNU](https://www.gnu.org/prep/standards/html_node/Command_002dLine-Interfaces.html) conventions.

```fsharp live collapse={21-29}
open EasyBuild.Cli

let options =
    args {
        let! all = Flag.create "--all" |> Flag.withShort 'a'
        and! verbose = Flag.create "--verbose" |> Flag.withShort 'v'
        and! output = CliOption.create "--output" Value.string |> CliOption.withShort 'o'
        and! files = Argument.create "<FILES>" Value.file |> Argument.many

        return
            {|
                All = all
                Verbose = verbose
                Output = output
                Files = files
            |}
    }

Cli.create "my-app"
|> Cli.withArgs options
|> Terminal.show
    [
        "-av"
        "-vo dist"
        "-odist"
        "--output=dist"
        "a.txt --all b.txt"
        "-- --all"
    ]
```

## Names

- Names are case-sensitive: `-v` and `-V` are different options.
- Long names can't be shortened: `--verb` is not `--verbose`.

## Short options

Short options can be grouped, and the last one can take a value:

| The user types | Same as |
| --- | --- |
| `-av` | `-a -v` |
| `-odist` | `-o dist` |
| `-vo dist` | `-v -o dist` |

## Values

- The value of a long option can follow `=`: `--output=dist` is the same as `--output dist`.
- An option always takes what comes next as its value: `--output --all` sets the output to `--all`.
- An option with an [implicit value](options-and-arguments.md#implicit-value) takes a value only after
  `=` or attached to its short name: `--pre-release=alpha`, `-palpha`.
- A flag takes no value. If it uses `Flag.withNegation`, `--no-color` turns `--color` off.

## Repeated options

- Giving an option twice is an error, unless it uses `CliOption.many` or `CliOption.atLeastOne`.
- Flags can be repeated.

## Order

- Options and arguments can be mixed, in any order.
- Everything after `--` is an argument, even if it starts with `-`.
- Everything after a `CliOption.rest` or a `Flag.rest` is [forwarded](options-and-arguments.md#forwarding-a-command-line).
