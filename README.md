# EasyBuild.Cli

Describe, parse and document command line interfaces in F# using function composition.

You describe your commands and options once. The parser, the help, the error messages and the shell
completion all come from that description. It runs on .NET, Native AOT included, and on Node.js
through Fable.

## Installation

```bash
dotnet add package EasyBuild.Cli
```

## Example

```fsharp
open EasyBuild.Cli

let greet =
    args {
        let! name = Argument.create "<NAME>" Value.string |> Argument.required
        and! times = CliOption.create "--times" Value.int |> CliOption.defaultTo 1
        and! shout = Flag.create "--shout"
        return name, times, shout
    }

[<EntryPoint>]
let main argv =
    Cli.create "greet"
    |> Cli.withArgs greet
    |> Cli.run
        argv
        (fun _ (name, times, shout) ->
            let text = $"Hello, {name}!"

            for _ in 1..times do
                printfn "%s" (if shout then text.ToUpperInvariant() else text)

            0
        )
```

```text
$ greet Ada --times 2 --shout
HELLO, ADA!
HELLO, ADA!

$ greet --help
Usage: greet [OPTIONS] <NAME>

Arguments:
  <NAME>

Options:
      --times <INTEGER>  [default: 1]
      --shout
  -h, --help             Show help

$ greet Ada --shuot
error: unknown option '--shuot'
  greet Ada --shuot
            ^^^^^^^ did you mean '--shout'?

Usage: greet [OPTIONS] <NAME>
Run 'greet --help' for more information.
```

## Documentation

Read the guide and the API reference at
[easybuild-org.github.io/EasyBuild.Cli](https://easybuild-org.github.io/EasyBuild.Cli/).
