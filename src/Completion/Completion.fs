namespace EasyBuild.Cli

open System
open EasyBuild.Cli.Shells

/// Functions for shell completion.
[<RequireQualifiedAccess>]
module Completion =

    /// <summary>
    /// Gives the completion candidates for the words after the program name.
    ///
    /// The last word is the word that the user completes. It can be empty.
    /// </summary>
    /// <param name="cli">The CLI.</param>
    /// <param name="words">The words after the program name. The last word is the word that the user completes.</param>
    let complete (cli: Cli<'Globals, 'Command>) (words: string list) : CompletionResult =
        Candidates.complete cli words

    /// <summary>
    /// Writes a completion result for the script of a shell that the library does not support.
    /// </summary>
    /// <param name="result">The completion result.</param>
    let render (result: CompletionResult) : string =
        // One candidate on each line, with a tab before its description. The last line is the directive, with a tab before the path prefix.
        let lines =
            result.Candidates
            |> List.map (fun candidate ->
                if String.IsNullOrEmpty candidate.Description then
                    candidate.Label
                else
                    candidate.Label + "\t" + candidate.Description
            )

        let directive = CompletionDirective.name result.Directive

        let directiveLine =
            if result.PathPrefix = "" then
                directive
            else
                directive + "\t" + result.PathPrefix

        String.Join("\n", lines @ [ directiveLine ])

    let private shells: (string * Shell) list =
        [
            "bash", Bash.shell
            "zsh", Zsh.shell
            "fish", Fish.shell
            "pwsh", PowerShell.shell
        ]

    /// <summary>
    /// Gives the text to print for a completion request.
    /// </summary>
    /// <param name="cli">The CLI.</param>
    /// <param name="words">The words of <c>CliResult.Complete</c>.</param>
    let answer (cli: Cli<'Globals, 'Command>) (words: string list) : string =
        let shell =
            shells |> List.tryFind (fun (name, _) -> List.tryHead words = Some(":" + name))

        match shell with
        | Some(_, shell) -> shell.Answer (complete cli) (List.tail words)
        | None -> complete cli words |> render

    let private isRelativePath (commandName: string) =
        commandName.IndexOfAny
            [|
                '/'
                '\\'
            |] > 0
        && not (commandName.StartsWith("~", StringComparison.Ordinal))
        && commandName.[1] <> ':'

    /// <summary>
    /// Gives the completion script for <c>shell</c>: <c>bash</c>, <c>zsh</c>, <c>fish</c> or <c>pwsh</c>.
    ///
    /// The script calls <c>commandName</c> to get the candidates.
    /// When it is a relative path, the script calls it only if the file contains <c>easybuild-cli: completion</c>.
    /// </summary>
    /// <param name="shell">The shell.</param>
    /// <param name="commandName">The command name that the script calls and registers.</param>
    let script (shell: string) (commandName: string) : string =
        let shell =
            match shells |> List.tryFind (fun (name, _) -> name = shell) with
            | Some(_, shell) -> shell
            | None -> invalidArg (nameof shell) $"Unsupported shell '{shell}'"

        // my-app and my.app must not give the same function name.
        let functionName =
            commandName
            |> String.collect (fun character ->
                if Char.IsDigit character || Char.IsLetter character || character = '_' then
                    string character
                else
                    "_" + (int character).ToString "x" + "_"
            )
            |> fun name -> "_" + name + "_completion"

        let baseName = commandName.Split('/', '\\') |> Array.last

        let guardLine =
            if isRelativePath commandName then
                shell.Guard
            else
                ""

        shell.Script
            .Replace("__GUARD__", guardLine)
            .Replace("__FUNCTION__", functionName)
            .Replace("__BASENAME__", baseName)
            .Replace("__COMMAND__", commandName)
