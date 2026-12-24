---
title: Testing a CLI
---

You can test a CLI without starting a process. The examples use `failwith`. Replace it with your
test framework's assertions.

## Parsing

Use `Cli.parse` to test the result of a command line. The first argument is a function that you provide,
which receives the name of an environment variable and returns its value, or `None`:

```fsharp live tab=console
open EasyBuild.Cli

let port =
    CliOption.create "--port" Value.int
    |> CliOption.withEnvironmentVariable "MY_APP_PORT"
    |> CliOption.defaultTo 8080

let cli = Cli.create "my-app" |> Cli.withArgs port

let environment = Map [ "MY_APP_PORT", "9000" ]

match Cli.parse environment.TryFind [ "--port"; "80" ] cli with
| Ok(CliResult.Parsed(_, 80, _)) -> printfn "The command line wins"
| other -> failwith $"Unexpected: %A{other}"

match Cli.parse environment.TryFind [] cli with
| Ok(CliResult.Parsed(_, 9000, _)) -> printfn "Then the environment variable"
| other -> failwith $"Unexpected: %A{other}"
```

## Checking the definition

`Cli.verify` returns the [mistakes](verification.md#what-it-finds) in the definition of your CLI:

```fsharp
match Cli.verify cli with
| [] -> ()
| problems -> failwith $"%A{problems}"
```

## Testing the help

`Help.render` returns the help as text, which you can use in a snapshot test:

```fsharp
Help.page cli HelpDetail.Long [ "build" ] |> Help.render
```

## Testing the handlers

To test your handlers and the exit code, use `Cli.runWith` with a [runtime](running.md#customizing)
that keeps the output:

```fsharp
let out = ResizeArray<string>()
let error = ResizeArray<string>()

let runtime =
    { CliRuntime.system () with
        Environment = fun _ -> None
        Out = out.Add
        Error = error.Add
        OutStyle = TextStyle.plain
        ErrorStyle = TextStyle.plain
        Width = None
    }

task {
    let! code = Cli.runWith runtime [| "biuld" |] handler cli

    if code <> 2 then
        failwith $"Unexpected exit code: {code}"
}
```

`Out` and `Error` only receive what EasyBuild.Cli prints, not what your handler prints.

If your commands use `Command.handle`, pass this handler to `Cli.runWith`:

```fsharp
let handler globals run cancellationToken = run globals cancellationToken
```
