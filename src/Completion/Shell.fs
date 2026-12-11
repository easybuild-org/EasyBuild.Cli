namespace EasyBuild.Cli.Shells

open System
open EasyBuild.Cli

/// The completion of one shell.
[<NoComparison; NoEquality>]
type internal ShellDriver =
    {
        /// The completion script, with placeholders for the names.
        Script: string
        /// The line of the script that looks for <c>ShellDriver.marker</c> in the file.
        Guard: string
        /// Gives the text that the script reads, from the words that it sends.
        Answer: (string list -> CompletionResult) -> string list -> string
    }

[<RequireQualifiedAccess>]
module internal ShellDriver =

    /// A relative path names another program in each directory, so the scripts run it only when the file contains this text.
    [<Literal>]
    let marker = "easybuild-cli: completion"

    let without (prefix: string) (text: string) : string =
        if text.StartsWith(prefix, StringComparison.Ordinal) then
            text.Substring prefix.Length
        else
            text

    /// <summary>
    /// Gives the lines that all the scripts read: the directive, the path to complete, the text before the path,
    /// <c>kept</c>, then one line for each candidate.
    /// </summary>
    /// <param name="complete">Gives the candidates for the words.</param>
    /// <param name="words">The words after the program name. The last word is the word that the user completes.</param>
    /// <param name="kept">The start of the last word, when the shell replaces only the text after it.</param>
    /// <param name="line">Writes a candidate. It can leave it out.</param>
    let answer
        (complete: string list -> CompletionResult)
        (words: string list)
        (kept: string)
        (line: CompletionDirective -> CompletionCandidate -> string option)
        : string
        =
        let result = complete words
        let current = words |> List.tryLast |> Option.defaultValue ""

        let prefix =
            if current.StartsWith(result.PathPrefix, StringComparison.Ordinal) then
                result.PathPrefix
            else
                ""

        let candidates =
            result.Candidates
            |> List.filter (fun candidate ->
                without kept candidate.Label <> ""
                && not (String.exists Char.IsControl candidate.Label)
            )
            |> List.choose (line result.Directive)

        String.Join(
            "\n",
            [
                CompletionDirective.name result.Directive
                without prefix current
                prefix
                kept
            ]
            @ candidates
        )
