namespace EasyBuild.Cli

open System
open EasyBuild.Cli.Shells

module internal CompletionInstall =

    let private isPath (name: string) =
        name.IndexOfAny
            [|
                '/'
                '\\'
            |]
        >= 0

    let private baseName (name: string) = name.Split('/', '\\') |> Array.last

    /// The command that prints the script of <c>shell</c> for <c>commandName</c>.
    let invocation (cliName: string) (shell: Shell) (commandName: string) : string =
        if commandName = cliName then
            $"{cliName} completion {Shell.name shell}"
        else
            $"{cliName} completion {Shell.name shell} --as {commandName}"

    /// The command that loads the script that <c>invocation</c> prints in the current shell.
    let tryIt (shell: Shell) (invocation: string) : string =
        match shell with
        | Shell.Bash -> $"eval \"$({invocation})\""
        | Shell.Zsh -> $"source <({invocation})"
        | Shell.Fish -> $"{invocation} | source"
        | Shell.PowerShell -> $"{invocation} | Out-String | Invoke-Expression"

    /// The steps that save the script that <c>invocation</c> prints where the shell loads it for <c>commandName</c>.
    let steps (shell: Shell) (invocation: string) (commandName: string) : string list =
        let name = baseName commandName

        match shell, isPath commandName with
        | Shell.Bash, true ->
            [
                $"mkdir -p ~/.local/share/bash-completion && {invocation} > ~/.local/share/bash-completion/{name}.bash"
                $"In ~/.bash_completion, add 'source ~/.local/share/bash-completion/{name}.bash'"
            ]
        | Shell.Bash, false ->
            [ $"{invocation} > ~/.local/share/bash-completion/completions/{name}" ]
        | Shell.Zsh, _ ->
            [
                $"mkdir -p ~/.zfunc && {invocation} > ~/.zfunc/_{name}"
                "In ~/.zshrc, add 'fpath+=~/.zfunc' before 'compinit'"
            ]
        | Shell.Fish, true -> [ $"{invocation} > ~/.config/fish/conf.d/{name}.fish" ]
        | Shell.Fish, false -> [ $"{invocation} > ~/.config/fish/completions/{name}.fish" ]
        | Shell.PowerShell, _ ->
            [
                $"{invocation} > (Join-Path (Split-Path $PROFILE) {name}.ps1)"
                $"In $PROFILE, add '. (Join-Path (Split-Path $PROFILE) {name}.ps1)'"
            ]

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
    let complete (cli: Cli<'Globals, 'Command>) (words: string seq) : CompletionResult =
        Candidates.complete cli (List.ofSeq words)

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

    let private driver (shell: Shell) : ShellDriver =
        match shell with
        | Shell.Bash -> Bash.driver
        | Shell.Zsh -> Zsh.driver
        | Shell.Fish -> Fish.driver
        | Shell.PowerShell -> PowerShell.driver

    /// <summary>
    /// Gives the text to print for a completion request.
    /// </summary>
    /// <param name="cli">The CLI.</param>
    /// <param name="words">The words of <c>CliResult.Complete</c>.</param>
    let answer (cli: Cli<'Globals, 'Command>) (words: string seq) : string =
        let words = List.ofSeq words

        let shell =
            Shell.all
            |> List.tryFind (fun shell -> List.tryHead words = Some(":" + Shell.name shell))

        match shell with
        | Some shell -> (driver shell).Answer (Candidates.complete cli) (List.tail words)
        | None -> Candidates.complete cli words |> render

    let private isRelativePath (commandName: string) =
        commandName.IndexOfAny
            [|
                '/'
                '\\'
            |] > 0
        && not (commandName.StartsWith("~", StringComparison.Ordinal))
        && commandName.[1] <> ':'

    /// <summary>
    /// Gives the completion script for <c>shell</c>.
    ///
    /// The script calls <c>commandName</c> to get the candidates.
    /// When it is a relative path, the script calls it only if the file contains <c>easybuild-cli: completion</c>.
    /// </summary>
    /// <param name="shell">The shell.</param>
    /// <param name="commandName">The command name that the script calls and registers.</param>
    let script (shell: Shell) (commandName: string) : string =
        let driver = driver shell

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
                driver.Guard
            else
                ""

        driver.Script
            .Replace("__GUARD__", guardLine)
            .Replace("__FUNCTION__", functionName)
            .Replace("__BASENAME__", baseName)
            .Replace("__COMMAND__", commandName)
