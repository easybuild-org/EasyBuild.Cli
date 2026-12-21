namespace EasyBuild.Cli

open System
open EasyBuild.Cli.Advanced

/// The position of a wrong token in the command line that an error report shows.
type ErrorLocation =
    {
        /// The command line, with the program name.
        CommandLine: string
        /// The first column of the token, from 0.
        Column: int
        /// The length of the token.
        Length: int
    }

/// One error of an error report.
type ErrorReportEntry =
    {
        /// The English message.
        Message: string
        /// The wrong token, when the error comes from the command line.
        Location: ErrorLocation option
        /// A suggestion, for example <c>did you mean '--verbose'?</c>
        Hint: string option
    }

/// The content of an error report. <c>Report.render</c> writes it as text.
type ErrorReport =
    {
        /// The errors, in the order of the command line.
        Entries: ErrorReportEntry list
        /// The usage line of the command.
        Usage: string
        /// The command line that shows the help of the command.
        HelpCommand: string
    }

/// Functions to make and write error reports.
[<RequireQualifiedAccess>]
module Report =

    let private resolve (cli: Cli<'Globals, 'Command>) (arguments: string list) =
        Resolve.resolve
            (Item.options cli.Globals.Items)
            cli.Version.IsSome
            cli.HelpCommand
            true
            cli.Root
            (Resolve.tokens arguments)

    let internal commandPath (cli: Cli<'Globals, 'Command>) (arguments: string list) : string list =
        resolve cli arguments |> Resolve.commandPath

    let internal deprecations
        (cli: Cli<'Globals, 'Command>)
        (arguments: string list)
        : string list
        =
        let resolution = resolve cli arguments

        let commandWarnings =
            resolution.Commands
            |> List.mapi (fun index command -> index, command)
            |> List.choose (fun (index, command) ->
                command.Deprecated
                |> Option.map (fun message ->
                    let fullName =
                        String.Join(" ", cli.Name :: List.take (index + 1) resolution.Path)

                    $"'{fullName}' is deprecated: {message}"
                )
            )

        let optionWarnings =
            let items, stopAtFirstPositional, tokens =
                match resolution.Target with
                | Target.Leaf(command, args) ->
                    let stopAtFirstPositional =
                        command |> Option.map _.StopAtFirstPositional |> Option.defaultValue false

                    cli.Globals.Items @ args.Items,
                    stopAtFirstPositional,
                    resolution.Pending @ resolution.Rest
                | _ -> cli.Globals.Items, false, resolution.Pending

            let deprecatedOptions =
                Item.options items |> List.filter (fun metadata -> metadata.Deprecated.IsSome)

            if deprecatedOptions.IsEmpty then
                []
            else
                let tokenized =
                    Tokenizer.tokenize
                        (fun _ -> None)
                        (fun _ -> None)
                        stopAtFirstPositional
                        []
                        items
                        tokens

                deprecatedOptions
                |> List.choose (fun metadata ->
                    match metadata.Deprecated with
                    | Some message when tokenized.Values.ContainsKey metadata.Long ->
                        Some $"'{metadata.Long}' is deprecated: {message}"
                    | _ -> None
                )

        commandWarnings @ optionWarnings

    let private visible (character: char) =
        match character with
        | '\n' -> "\\n"
        | '\r' -> "\\r"
        | '\t' -> "\\t"
        | character when Char.IsControl character -> "\\x" + (int character).ToString("x2")
        | character -> string character

    let private quote (text: string) =
        let text = text |> String.collect visible

        if text = "" || text |> Seq.exists Char.IsWhiteSpace then
            "'" + text.Replace("'", "'\\''") + "'"
        else
            text

    let private withoutSuggestion (error: CliError) =
        match error.Kind with
        | CliErrorKind.UnknownOption(name, Some suggestion) ->
            Some(
                { error with
                    Kind = CliErrorKind.UnknownOption(name, None)
                },
                suggestion
            )
        | CliErrorKind.UnknownCommand(name, Some suggestion) ->
            Some(
                { error with
                    Kind = CliErrorKind.UnknownCommand(name, None)
                },
                suggestion
            )
        | _ -> None

    /// <summary>
    /// Makes the error report of a command line.
    /// </summary>
    /// <param name="cli">The CLI.</param>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="errors">The errors that <c>Cli.parse</c> gives.</param>
    let create
        (cli: Cli<'Globals, 'Command>)
        (arguments: string seq)
        (errors: CliError list)
        : ErrorReport
        =
        let arguments = List.ofSeq arguments
        // The program name is the first word, so argument N is words[N + 1].
        let words = cli.Name :: (arguments |> List.map quote)
        let commandLine = String.Join(" ", words)

        let location (index: int) =
            if index < 0 || index >= arguments.Length then
                None
            else
                let column =
                    words |> List.take (index + 1) |> List.sumBy (fun word -> word.Length + 1)

                Some
                    {
                        CommandLine = commandLine
                        Column = column
                        Length = max 1 words.[index + 1].Length
                    }

        let entry (error: CliError) =
            let location =
                match error.Source with
                | Some(Source.CommandLine index) -> location index
                | _ -> None

            match location, withoutSuggestion error with
            | Some location, Some(plain, suggestion) ->
                {
                    Message = CliError.message plain
                    Location = Some location
                    Hint = Some $"did you mean '{suggestion}'?"
                }
            | location, _ ->
                {
                    Message = CliError.message error
                    Location = location
                    Hint = None
                }

        let path = commandPath cli arguments

        {
            Entries = errors |> List.map entry
            Usage = (Help.page cli HelpDetail.Short path).Usage
            HelpCommand = String.Join(" ", cli.Name :: path @ [ "--help" ])
        }

    /// <summary>
    /// Writes an error report as text with a style.
    /// </summary>
    /// <param name="style">The style that decorates the text.</param>
    /// <param name="report">The error report.</param>
    let renderWith (style: TextStyle) (report: ErrorReport) : string =
        let entry (item: ErrorReportEntry) =
            [
                style.Error "error:" + " " + item.Message
                match item.Location with
                | Some location ->
                    "  " + location.CommandLine

                    let carets =
                        "  "
                        + String(' ', location.Column)
                        + style.Pointer(String('^', location.Length))

                    match item.Hint with
                    | Some hint -> carets + " " + style.Hint hint
                    | None -> carets
                | None -> ()
            ]

        let lines =
            (report.Entries |> List.collect entry)
            @ [
                ""
                style.Heading "Usage:" + " " + report.Usage.Replace("\n", "\n       ")
                $"Run '{style.Label report.HelpCommand}' for more information."
            ]

        String.Join("\n", lines)

    /// <summary>
    /// Writes an error report as plain text.
    /// </summary>
    /// <param name="report">The error report.</param>
    let render (report: ErrorReport) : string = renderWith TextStyle.plain report

    /// <summary>
    /// Writes a warning line, with the <c>warning:</c> prefix.
    /// </summary>
    /// <param name="style">The style that decorates the text.</param>
    /// <param name="message">The text after the prefix.</param>
    let warning (style: TextStyle) (message: string) : string =
        style.Warning "warning:" + " " + message
