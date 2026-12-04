module EasyBuild.Cli.Shells.App.Program

open System.IO
open EasyBuild.Cli

let private suggest (suggestions: string list) =
    Value.string |> Value.withCompletion (fun _ -> suggestions)

let private show =
    args {
        let! values =
            Argument.create
                "<VALUE>"
                (suggest
                    [
                        "two words"
                        "it's"
                        "a:b"
                        "$(touch executed)"
                    ])
            |> Argument.many

        and! name = CliOption.create "--name" (suggest [ "two words" ]) |> CliOption.many
        and! files = CliOption.create "--files" (Value.list ',' Value.file) |> CliOption.many

        // PowerShell completes b.txt to ./b.txt
        return values @ name @ (files |> List.concat |> List.map Path.GetFileName)
    }

let private pick =
    Argument.create "<VALUE>" (Value.choice [ "single", "single" ])
    |> Argument.required
    |> Args.map List.singleton

let private cli =
    Cli.create "shell-app"
    |> Cli.withCommands
        [
            Command.create "show" show
            Command.create "pick" pick
        ]

[<EntryPoint>]
let main arguments =
    cli
    |> Cli.run
        arguments
        (fun () values ->
            let text = values |> String.concat "|"
            printfn $"RESULT<%s{text}>"
            0
        )
