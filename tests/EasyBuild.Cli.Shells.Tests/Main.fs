module EasyBuild.Cli.Shells.Tests.Main

open System
open System.IO
open EasyBuild.Cli.Shells.Tests.Shell
open Scriptorium.Nib.Assertion
open Scriptorium.Quill
open type Scriptorium.Quill.Test
open type Scriptorium.Quill.Runner

let private input (before: string) (after: string) =
    {
        Before = before
        After = Some after
    }

let private marked = scriptPath "marked"
let private unmarked = scriptPath "unmarked"

let private cases =
    [
        "completes a command", input "shell-app sh" "x", "x"
        "completes an option", input "shell-app show --na" "x", "x"
        "completes a new word", input "shell-app pick " "", "single"
        "completes a value with a space", input "shell-app show tw" "", "two words"
        "completes a value after an open quote", input "shell-app show \"tw" "", "two words"
        "completes the value of an option", input "shell-app show --name=tw" "", "two words"
        "completes a value with a quote", input "shell-app show i" "", "it's"
        "completes a value with a colon", input "shell-app show a:" "", "a:b"
        "completes a file", input "shell-app show --files my" "", "my file.txt"
        "completes a file in a list", input "shell-app show --files a.txt,b" "", "a.txt|b.txt"
        "completes a file in the value of an option",
        input "shell-app show --files=a.txt,b" "",
        "a.txt|b.txt"
        "completes a program called through a function", input "wrapped show tw" "", "two words"
        "completes a program called by its relative path",
        input $"%s{marked} show tw" "",
        "two words"
        "completes a new word after a relative path", input $"%s{marked} pick " "", "single"
    ]

let private bashCases =
    [
        "completes a file after an open quote",
        input "shell-app show --files \"my" "",
        "my file.txt"
        "completes a file in a directory", input "shell-app show --files sr" "ma\t", "main.fs"
    ]

/// fish gives the suggestion, and the other shells give the result of the command.
let private suggestions =
    Map
        [
            "completes a command", "show"
            "completes an option", "--name"
            "completes the value of an option", "--name=two words"
            "completes a file in a list", "a.txt,b.txt"
            "completes a file in the value of an option", "--files=a.txt,b.txt"
        ]

let private check run input (expected: string) =
    inDirectory (fun directory ->
        let output: string = run directory input

        if not (output.Contains $"RESULT<%s{expected}>") then
            failwith $"Expected RESULT<%s{expected}> in:\n%s{output}"

        assertThat (File.Exists(Path.Combine(directory, "executed"))) isFalse
    )

let private shellTests (name: string) run (commandSuggestion: string option) =
    testList (
        name,
        // A shell can take several seconds to start on a CI runner.
        Configurers.timeout 30000,
        [
            for case, input, result in
                cases
                @ (if name.StartsWith "bash" then
                       bashCases
                   else
                       []) do
                let expected =
                    if name = "fish" then
                        suggestions |> Map.tryFind case |> Option.defaultValue result
                    else
                        result

                test (case, fun _ -> check run input expected)

            match commandSuggestion with
            | Some typed ->
                test (
                    "does not run a suggestion",
                    fun _ -> check run (input $"shell-app show %s{typed}" "") "$(touch executed)"
                )
            | None -> ()

            test (
                "does not run a relative path without the comment",
                fun _ ->
                    inDirectory (fun directory ->
                        let output: string =
                            run
                                directory
                                {
                                    Before = $"%s{unmarked} pick "
                                    After = None
                                }

                        assertThat (output.Contains "RESULT<") isTrue
                        assertThat (File.Exists(Path.Combine(directory, "ran.log"))) isFalse
                    )
            )
        ]
    )

[<EntryPoint>]
let main _ =
    let shells =
        [
            if not (OperatingSystem.IsWindows()) then
                "bash", bash, Some "\\$"
                // bash 5 does not escape $ when it quotes a candidate in double quotes, and bash 3.2 does.
                "bash without compopt", bashWithoutCompopt, None
                "zsh", zsh, Some "\\$"
                "fish", fish, None
            "pwsh", powerShell, Some "'$"
        ]

    let isContinuousIntegration = Environment.GetEnvironmentVariable "CI" = "true"

    runTests
        [
            for name, run, commandSuggestion in shells do
                if isContinuousIntegration || isInstalled (name.Split ' ').[0] then
                    shellTests name run commandSuggestion
                else
                    printfn $"%s{name} is not installed: its tests do not run"
        ]
