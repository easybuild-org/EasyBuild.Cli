---
title: Values
---

A `Value<'T>` turns the text typed by the user into a `'T`, or into an error message.

```fsharp live collapse={25-31}
open System
open EasyBuild.Cli

type Level =
    | Debug
    | Release

let options =
    args {
        let! jobs = CliOption.create "--jobs" (Value.int |> Value.between 1 8) |> CliOption.defaultTo 4

        and! timeout =
            CliOption.create "--timeout" Value.duration
            |> CliOption.defaultTo (TimeSpan.FromMinutes 5.0)

        and! level =
            CliOption.create "--level" (Value.choice [ "debug", Debug; "release", Release ])
            |> CliOption.defaultTo Debug

        return jobs, timeout.TotalSeconds, level
    }

Cli.create "my-app"
|> Cli.withArgs options
|> Terminal.show
    [
        "--timeout 1h30m --level release"
        "--jobs 12"
        "--level fast"
        "--help"
    ]
```

## Built-in values

| Value | Type | Accepts | In the help |
| --- | --- | --- | --- |
| `Value.string{:fsharp}` | `string` | Any text | `<VALUE>` |
| `Value.file{:fsharp}` | `string` | Any text, completed with files | `<FILE>` |
| `Value.directory{:fsharp}` | `string` | Any text, completed with directories | `<DIRECTORY>` |
| `Value.int{:fsharp}` | `int` | `42`, `-1` | `<INTEGER>` |
| `Value.int64{:fsharp}` | `int64` | `9000000000` | `<INTEGER>` |
| `Value.float{:fsharp}` | `float` | `1.5`, `.5`, `1e3` | `<NUMBER>` |
| `Value.duration{:fsharp}` | `TimeSpan` | `500ms`, `30s`, `5m`, `1h30m`, `2d` | `<DURATION>` |
| `Value.uri{:fsharp}` | `Uri` | An absolute URI, like `https://example.com` | `<URI>` |
| `Value.guid{:fsharp}` | `Guid` | `6f9619ff-8b86-d011-b42d-00c04fc964ff` | `<GUID>` |

`Value.file` and `Value.directory` don't check that the path exists.

## Choices

`Value.choice` accepts a fixed list of words, each with the value it gives you, like
`--level` above. The help lists the words, and the shell completes them (`Value.withCompletion` is
ignored on a choice).

The words are case-sensitive. If the user types a word that is not in the list, the error suggests
the closest word when one is close enough, like `did you mean 'release'?` for `Release` or `relase`.

## Lists

`Value.list` splits one value into several, like `net8,net9`. Combine it with `CliOption.many` to also
accept the option several times:

```fsharp live collapse={10-15}
open EasyBuild.Cli

let targets =
    CliOption.create "--target" (Value.list ',' Value.string)
    |> CliOption.many
    |> Args.map List.concat

Cli.create "my-app"
|> Cli.withArgs targets
|> Terminal.show
    [
        "--target net8,net9"
        "--target net8 --target net9"
        "--help"
    ]
```

## Pairs

`Value.keyValue` splits a text at the first separator, and gives you both sides:

```fsharp live collapse={10-15}
open EasyBuild.Cli

let properties =
    CliOption.create "--property" (Value.keyValue '=' Value.string Value.string)
    |> CliOption.withShort 'p'
    |> CliOption.many

Cli.create "my-app"
|> Cli.withArgs properties
|> Terminal.show
    [
        "-p Configuration=Release -p Version=1.0"
        "-p Configuration"
        "--help"
    ]
```

## Restricting a value

`Value.between` sets a minimum and a maximum, for any type that can be compared. For anything else,
use `Value.validate`:

```fsharp live collapse={14-18}
open EasyBuild.Cli

let even =
    Value.int
    |> Value.validate (fun number ->
        if number % 2 = 0 then
            Ok number
        else
            Error $"'%i{number}' is not an even number"
    )

Cli.create "my-app"
|> Cli.withArgs (CliOption.create "--size" even |> CliOption.required)
|> Terminal.show
    [
        "--size 4"
        "--size 5"
    ]
```

## Your own values

If the conversion can't fail, use `Value.map`:

```fsharp
Value.file |> Value.map FileInfo
```

If the conversion can fail, use `Value.tryMap`. An `Error` contains the message that the user sees:

```fsharp
Value.int
|> Value.tryMap (fun number ->
    if number > 0 && number < 65536 then
        Ok(uint16 number)
    else
        Error $"'%i{number}' is not a port"
)
```

To parse the text yourself, use `Value.create`. It takes the placeholder to show in the help, and a parse
function:

```fsharp live collapse={33-38}
open EasyBuild.Cli

type Version =
    {
        Major: int
        Minor: int
    }

let version =
    Value.create
        "<VERSION>"
        (fun text ->
            match text.Split '.' |> Array.map System.Int32.TryParse with
            | [| true, major; true, minor |] ->
                Ok
                    {
                        Major = major
                        Minor = minor
                    }
            | _ -> Error $"'%s{text}' is not a version"
        )
    |> Value.withFormat (fun version -> $"%i{version.Major}.%i{version.Minor}")

Cli.create "my-app"
|> Cli.withArgs (
    CliOption.create "--target" version
    |> CliOption.defaultTo
        {
            Major = 1
            Minor = 0
        }
)
|> Terminal.show
    [
        "--target 2.1"
        "--target two"
        "--help"
    ]
```

`Value.withFormat` tells the help how to write the default value. `Value.map` and `Value.tryMap` drop
it, so put it last.

## Help and completion

These functions change how a value is presented:

| Function | Effect |
| --- | --- |
| `Value.withPlaceholder "<NAME>"{:fsharp}` | Replaces the placeholder in the help |
| `Value.withNote "1 to 65535"{:fsharp}` | Adds a note in brackets after the description |
| `Value.withFormat string{:fsharp}` | Writes the default value in the help |
| `Value.withHint ValueHint.File{:fsharp}` | Completes with files. Also `ValueHint.Directory{:fsharp}`, and `ValueHint.Any{:fsharp}` for neither. |
| `Value.withCompletion (fun typed -> [ ... ]){:fsharp}` | Completes with your own suggestions (ignored when `Value.choice{:fsharp}` is used) |
| `Value.withCompletionCandidates (fun typed -> [ ... ]){:fsharp}` | Same, with a [description](completion.md#completing-values) next to each suggestion |
