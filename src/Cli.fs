namespace EasyBuild.Cli

open System
open System.Threading
open System.Threading.Tasks
open Fable.Core
open EasyBuild.Cli.Advanced

/// Functions to define, parse, check and run a CLI.
[<RequireQualifiedAccess>]
module Cli =

    /// <summary>
    /// Creates a CLI with its program name. It has no command and no global option.
    /// </summary>
    /// <param name="name">The program name.</param>
    let create (name: string) : Cli<unit, 'Command> =
        {
            Name = name
            Version = None
            Description = ""
            Globals = Args.succeed ()
            Root = Node.Group []
            Configuration = fun _ -> None
            HelpCommand = false
        }

    /// <summary>
    /// Sets the text that <c>--version</c> shows.
    /// </summary>
    /// <param name="version">The version text.</param>
    /// <param name="cli">The CLI.</param>
    let withVersion (version: string) (cli: Cli<'Globals, 'Command>) : Cli<'Globals, 'Command> =
        { cli with
            Version = Some version
        }

    /// <summary>
    /// Sets the description at the top of the root help.
    /// </summary>
    /// <param name="help">The description.</param>
    /// <param name="cli">The CLI.</param>
    let withHelp (help: string) (cli: Cli<'Globals, 'Command>) : Cli<'Globals, 'Command> =
        { cli with
            Description = help
        }

    /// <summary>
    /// Sets the commands of the CLI.
    /// </summary>
    /// <param name="commands">The commands.</param>
    /// <param name="cli">The CLI.</param>
    let withCommands
        (commands: Command<'Command> list)
        (cli: Cli<'Globals, 'Command>)
        : Cli<'Globals, 'Command>
        =
        { cli with
            Root = Node.Group commands
        }

    /// <summary>
    /// Sets the options and arguments of a CLI without commands.
    /// </summary>
    /// <param name="args">The options and arguments.</param>
    /// <param name="cli">The CLI.</param>
    let withArgs (args: Args<'Command>) (cli: Cli<'Globals, 'Command>) : Cli<'Globals, 'Command> =
        { cli with
            Root = Node.Leaf args
        }

    /// <summary>
    /// Sets the global options. The user can give them before or after the command, and help shows them on each page.
    /// </summary>
    /// <param name="globals">The global options.</param>
    /// <param name="cli">The CLI.</param>
    let withGlobals (globals: Args<'Globals>) (cli: Cli<unit, 'Command>) : Cli<'Globals, 'Command> =
        {
            Name = cli.Name
            Version = cli.Version
            Description = cli.Description
            Globals = globals
            Root = cli.Root
            Configuration = cli.Configuration
            HelpCommand = cli.HelpCommand
        }

    /// <summary>
    /// Sets the function that reads a configuration key. See <c>CliOption.withConfigurationKey</c>.
    /// </summary>
    /// <param name="configuration">The function that gives the value of a key, or <c>None</c>.</param>
    /// <param name="cli">The CLI.</param>
    let withConfiguration
        (configuration: string -> string option)
        (cli: Cli<'Globals, 'Command>)
        : Cli<'Globals, 'Command>
        =
        { cli with
            Configuration = configuration
        }

    /// <summary>
    /// Adds a <c>help</c> command to the root. <c>my-app help build</c> shows the same help as <c>my-app build --help</c>.
    /// </summary>
    /// <param name="cli">The CLI.</param>
    let withHelpCommand (cli: Cli<'Globals, 'Command>) : Cli<'Globals, 'Command> =
        { cli with
            HelpCommand = true
        }

    let private helpDetail (text: string) =
        match text with
        | "-h" -> Some HelpDetail.Short
        | "--help" -> Some HelpDetail.Long
        | _ -> None

    let private isOption = Tokenizer.isOption

    let private position (error: CliError) =
        match error.Source with
        | Some(Source.CommandLine index) -> index
        // An error without a token comes last.
        | _ -> System.Int32.MaxValue

    /// <summary>
    /// Parses a command line.
    ///
    /// <c>environment</c> reads an environment variable. The function has no side effects.
    /// An <c>Error</c> contains all the usage errors, in the order of the command line.
    /// </summary>
    /// <param name="environment">The function that reads an environment variable.</param>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="cli">The CLI.</param>
    let parse
        (environment: string -> string option)
        (arguments: string seq)
        (cli: Cli<'Globals, 'Command>)
        : Result<CliResult<'Globals, 'Command>, CliError list>
        =
        let globalOptions = Item.options cli.Globals.Items

        let tokens = arguments |> List.ofSeq |> Resolve.tokens

        let combine (errors: CliError list) (result: Result<'Value, CliError list>) =
            match errors, result with
            | [], Ok value -> Ok value
            | errors, Error runErrors -> Error(errors @ runErrors)
            | errors, Ok _ -> Error errors

        // Finds a built-in option such as --help. It skips the values of options and the tokens after --.
        let scanOptions
            (options: OptionMetadata list)
            stopAtFirstPositional
            (pick: string -> 'Found option)
            rest
            =
            let rec scan (tokens: Token list) =
                match tokens with
                | [] -> None
                | token :: _ when token.Text = "--" -> None
                | token :: rest when isOption token.Text ->
                    match pick token.Text with
                    | Some found -> Some found
                    | None when (Tokenizer.restOption options token.Text).IsSome -> None
                    | None ->
                        match Tokenizer.optionTakingValue options token.Text, rest with
                        | Some _, _ :: afterValue -> scan afterValue
                        | _ -> scan rest
                | _ :: rest when stopAtFirstPositional -> None
                | _ :: rest -> scan rest

            scan rest

        // The options that already have an error.
        let optionsWithErrors (options: OptionMetadata list) (errors: CliError list) =
            errors
            |> List.choose (fun error ->
                match error.Kind with
                | CliErrorKind.MissingOptionValue(name, _) ->
                    options
                    |> List.tryFind (fun metadata ->
                        OptionMetadata.hasName name metadata
                        || name.Length = 2 && OptionMetadata.hasShort name.[1] metadata
                    )
                    |> Option.map _.Long
                | CliErrorKind.UnexpectedValue name
                | CliErrorKind.UnknownOption(_, Some name) ->
                    options |> List.tryFind (OptionMetadata.hasName name) |> Option.map _.Long
                | _ -> None
            )

        // app --port build: the value of a command option cannot come from after the command name.
        let withoutMisplaced (options: OptionMetadata list) (pending: Token list) =
            let rec loop kept errors (tokens: Token list) =
                match tokens with
                | [] -> List.rev kept, List.rev errors
                | token :: rest when (Tokenizer.restOption globalOptions token.Text).IsSome ->
                    List.rev kept @ token :: rest, List.rev errors
                | token :: rest ->
                    match
                        Tokenizer.optionTakingValue globalOptions token.Text,
                        Tokenizer.optionTakingValue options token.Text,
                        rest
                    with
                    | Some _, _, value :: afterValue ->
                        loop (value :: token :: kept) errors afterValue
                    | None, Some metadata, _ ->
                        let name =
                            if token.Text.StartsWith("--", System.StringComparison.Ordinal) then
                                token.Text
                            else
                                "-" + token.Text.Substring(token.Text.Length - 1)

                        let error =
                            CliError.create
                                (CliErrorKind.MissingOptionValue(name, metadata.Placeholder.Value))
                                (Some token.Source)

                        loop kept (error :: errors) rest
                    | _ -> loop (token :: kept) errors rest

            loop [] [] pending

        // --version only works before the first command name.
        let builtInOptions namesCommand =
            if not namesCommand && cli.Version.IsSome then
                [
                    "--help"
                    "--version"
                ]
            else
                [ "--help" ]

        let leaf path namesCommand stopAtFirstPositional (args: Args<'Command>) pending rest =
            let options = globalOptions @ Item.options args.Items

            let builtIn (text: string) =
                match helpDetail text with
                | Some detail -> Some(CliResult.ShowHelp(path, detail))
                | None when Tokenizer.isShortHelp options text ->
                    Some(CliResult.ShowHelp(path, HelpDetail.Short))
                | None when text = "--version" && not namesCommand && cli.Version.IsSome ->
                    Some(CliResult.ShowVersion cli.Version.Value)
                | None -> None

            // --help wins over usage errors.
            match
                scanOptions options stopAtFirstPositional builtIn pending
                |> Option.orElseWith (fun () ->
                    scanOptions options stopAtFirstPositional builtIn rest
                )
            with
            | Some result -> Ok result
            | None ->
                let pending, misplaced = withoutMisplaced options pending

                let tokenized =
                    Tokenizer.tokenize
                        environment
                        cli.Configuration
                        stopAtFirstPositional
                        (builtInOptions namesCommand)
                        (cli.Globals.Items @ args.Items)
                        (pending @ rest)

                let errors = misplaced @ tokenized.Errors

                // A required option with a typo or without its value is also missing: only the first error is useful.
                let blamed = optionsWithErrors options errors

                let runErrors (result: Result<'Value, CliError list>) =
                    result
                    |> Result.mapError (
                        List.filter (fun error ->
                            let isUncertain =
                                error.Source
                                |> Option.exists (fun source ->
                                    List.contains source tokenized.Uncertain
                                )

                            not isUncertain
                            && match error.Kind with
                               | CliErrorKind.MissingRequiredOption(name = name) ->
                                   not (List.contains name blamed)
                               | CliErrorKind.MissingAlternative names ->
                                   Parsing.exclusiveGroups (cli.Globals.Items @ args.Items)
                                   |> List.exists (fun alternatives ->
                                       Parsing.alternativeNames alternatives = names
                                       && alternatives
                                          |> List.collect Item.options
                                          |> List.exists (fun metadata ->
                                              List.contains metadata.Long blamed
                                          )
                                   )
                                   |> not
                               // The check ran on an incomplete result.
                               | CliErrorKind.Validation _ -> errors.IsEmpty
                               | _ -> true
                        )
                    )

                let both = Args.map2 (fun globals command -> globals, command) cli.Globals args

                both.Run tokenized.Values
                |> runErrors
                |> combine errors
                |> Result.map CliResult.Parsed

        let afterPending
            namesCommand
            pending
            (run: unit -> Result<CliResult<'Globals, 'Command>, CliError list>)
            =
            let tokenized =
                Tokenizer.tokenize
                    environment
                    cli.Configuration
                    false
                    (builtInOptions namesCommand)
                    cli.Globals.Items
                    pending

            match tokenized.Errors with
            | [] -> run ()
            | errors -> Error errors

        let completionCommand (rest: Token list) =
            match scanOptions (Item.options CompletionCommand.args.Items) false helpDetail rest with
            | Some detail -> Ok(CliResult.ShowHelp([ "completion" ], detail))
            | None ->
                let tokenized =
                    Tokenizer.tokenize
                        (fun _ -> None)
                        (fun _ -> None)
                        false
                        [ "--help" ]
                        CompletionCommand.args.Items
                        rest

                CompletionCommand.args.Run tokenized.Values
                |> combine tokenized.Errors
                |> Result.bind (fun (shell, commandName) ->
                    match commandName with
                    | Some name -> Ok(CliResult.ShowCompletionScript(shell, name))
                    | None when Seq.exists Char.IsWhiteSpace cli.Name ->
                        Error
                            [
                                CliError.create
                                    (CliErrorKind.MissingRequiredOption(
                                        "--as",
                                        "<NAME>",
                                        None,
                                        None
                                    ))
                                    None
                            ]
                    | None -> Ok(CliResult.ShowCompletionScript(shell, cli.Name))
                )

        let unknownCommand path (commands: Command<'Command> list) (token: Token) =
            let names =
                [
                    for command in commands do
                        if not command.Hidden then
                            command.Name
                    if List.isEmpty path then
                        "completion"
                    if List.isEmpty path && cli.HelpCommand then
                        "help"
                ]

            Error
                [
                    CliError.create
                        (CliErrorKind.UnknownCommand(token.Text, Suggest.closest names token.Text))
                        (Some token.Source)
                ]

        let helpCommand (rest: Token list) =
            let words = rest |> List.filter (fun token -> (helpDetail token.Text).IsNone)

            match Resolve.helpTopic [] cli.Root words with
            | path, _, [] -> Ok(CliResult.ShowHelp(path, HelpDetail.Long))
            | [], _, [ token ] when token.Text = "help" ->
                Ok(CliResult.ShowHelp([], HelpDetail.Long))
            | [], _, token :: _ when token.Text = "completion" ->
                Ok(CliResult.ShowHelp([ "completion" ], HelpDetail.Long))
            | _, _, token :: _ when isOption token.Text ->
                Error
                    [
                        CliError.create
                            (CliErrorKind.UnknownOption(token.Text, None))
                            (Some token.Source)
                    ]
            | path, Node.Group commands, token :: _ -> unknownCommand path commands token
            | _, Node.Leaf _, token :: _ ->
                Error
                    [
                        CliError.create
                            (CliErrorKind.UnexpectedArgument token.Text)
                            (Some token.Source)
                    ]

        let result =
            match tokens with
            | first :: rest when first.Text = "__complete" ->
                Ok(CliResult.Complete(rest |> List.map _.Text))
            | _ ->
                let resolution =
                    Resolve.resolve
                        globalOptions
                        cli.Version.IsSome
                        cli.HelpCommand
                        true
                        cli.Root
                        tokens

                let path = resolution.Path
                let pending = resolution.Pending

                match resolution.Target with
                | Target.Version -> Ok(CliResult.ShowVersion cli.Version.Value)
                | Target.CompletionCommand ->
                    afterPending
                        resolution.NamesCommand
                        pending
                        (fun () -> completionCommand resolution.Rest)
                | Target.HelpCommand ->
                    afterPending
                        resolution.NamesCommand
                        pending
                        (fun () -> helpCommand resolution.Rest)
                | Target.Group(_, GroupStop.End) ->
                    afterPending
                        resolution.NamesCommand
                        pending
                        (fun () -> Ok(CliResult.ShowHelp(path, HelpDetail.Short)))
                | Target.Group(_, GroupStop.Help token) ->
                    Ok(
                        CliResult.ShowHelp(
                            path,
                            helpDetail token.Text |> Option.defaultValue HelpDetail.Short
                        )
                    )
                | Target.Group(_, GroupStop.DoubleDash token) ->
                    Error [ CliError.create CliErrorKind.MissingCommand (Some token.Source) ]
                | Target.Group(commands, GroupStop.Unknown token) ->
                    unknownCommand path commands token
                | Target.Leaf(command, args) ->
                    let stopAtFirstPositional =
                        command |> Option.map _.StopAtFirstPositional |> Option.defaultValue false

                    leaf
                        path
                        resolution.NamesCommand
                        stopAtFirstPositional
                        args
                        pending
                        resolution.Rest

        result
        |> Result.mapError (
            List.sortWith (fun first second -> compare (position first) (position second))
        )

    /// <summary>
    /// Finds the mistakes in the definition of a CLI.
    ///
    /// An empty list means that the definition has no known mistake.
    /// </summary>
    /// <param name="cli">The CLI.</param>
    let verify (cli: Cli<'Globals, 'Command>) : CliProblem list =
        let problems = ResizeArray<CliProblem>()

        let report path kind =
            problems.Add
                {
                    Path = path
                    Kind = kind
                }

        let duplicates (values: 'Value list) =
            values
            |> List.countBy id
            |> List.filter (fun (_, count) -> count > 1)
            |> List.map fst

        let globalOptions = Item.options cli.Globals.Items

        let checkNames
            path
            (ownOptions: OptionMetadata list)
            (inherited: OptionMetadata list)
            reservesVersion
            =
            let all = inherited @ ownOptions
            let names = List.collect OptionMetadata.names
            // The check of the global options already reports these.
            let inheritedLongs = inherited |> names |> duplicates
            let inheritedShorts = inherited |> List.choose _.Short |> duplicates

            for name in all |> names |> duplicates |> List.except inheritedLongs do
                report path (CliProblemKind.DuplicateOption name)

            for short in all |> List.choose _.Short |> duplicates |> List.except inheritedShorts do
                report path (CliProblemKind.DuplicateShortOption short)

            let inheritedNames = names inherited

            for metadata in all do
                for other in all do
                    let isOwn =
                        not (
                            List.contains metadata.Long inheritedNames
                            && List.contains other.Long inheritedNames
                        )

                    if isOwn && other.Negatable then
                        for name in OptionMetadata.names metadata do
                            for otherName in OptionMetadata.names other do
                                if name = OptionMetadata.negation otherName then
                                    report path (CliProblemKind.UnreachableOption(name, otherName))

            for metadata in ownOptions do
                for name in OptionMetadata.names metadata do
                    if
                        not (name.StartsWith("--", System.StringComparison.Ordinal))
                        || name.Length < 3
                        || name.Contains "="
                        || name.Contains " "
                    then
                        report path (CliProblemKind.InvalidOptionName name)

                    if name = "--help" || (reservesVersion && name = "--version") then
                        report path (CliProblemKind.ReservedOption name)

                if metadata.Short = Some '-' then
                    report path (CliProblemKind.InvalidOptionName "--")

                if metadata.Short = Some 'h' then
                    report path (CliProblemKind.ReservedOption "-h")

                if
                    metadata.DefaultState = Some true
                    && not metadata.Negatable
                    && metadata.EnvironmentVariable.IsNone
                    && metadata.ConfigurationKey.IsNone
                then
                    report path (CliProblemKind.UnnegatableDefaultTrue metadata.Long)

                for mistake in metadata.ValueMistakes |> List.distinct do
                    report path (CliProblemKind.InvalidValue(metadata.Long, mistake))

                match metadata.ImplicitValue with
                | Some implicitValue when
                    not metadata.Choices.IsEmpty
                    && not (List.contains implicitValue metadata.Choices)
                    ->
                    let keys = String.concat ", " metadata.Choices

                    report
                        path
                        (CliProblemKind.InvalidValue(
                            metadata.Long,
                            $"implicit value: '{implicitValue}' is not one of: {keys}"
                        ))
                | _ -> ()

                if metadata.ImplicitValue.IsSome && metadata.RestName.IsSome then
                    report
                        path
                        (CliProblemKind.InvalidValue(
                            metadata.Long,
                            "a rest option cannot have an implicit value"
                        ))

        let checkPositionals path (items: Item list) =
            let positionals =
                Item.flatten items
                |> List.filter (
                    function
                    | Item.Argument _
                    | Item.Rest _ -> true
                    | _ -> false
                )

            let rec checkLast (positionals: Item list) =
                match positionals with
                | []
                | [ _ ] -> ()
                | Item.Argument metadata :: rest ->
                    if metadata.Repeatable then
                        report path (CliProblemKind.NotLast metadata.Name)

                    checkLast rest
                | Item.Rest name :: rest ->
                    report path (CliProblemKind.NotLast name)
                    checkLast rest
                | _ :: rest -> checkLast rest

            checkLast positionals

            // Positional values are given in order, so a required argument after an optional one can never be reached alone.
            let rec checkOrder (seenOptional: bool) (items: Item list) : bool =
                items
                |> List.fold
                    (fun seenOptional item ->
                        match item with
                        | Item.Argument metadata ->
                            if metadata.Required && seenOptional then
                                report path (CliProblemKind.RequiredAfterOptional metadata.Name)

                            seenOptional || not metadata.Required || metadata.Repeatable
                        | Item.Section(_, children) -> checkOrder seenOptional children
                        // The user can omit the whole group.
                        | Item.AllOrNone children ->
                            let seenOptional = checkOrder seenOptional children
                            seenOptional || not (Item.arguments children).IsEmpty
                        | Item.Exclusive alternatives ->
                            alternatives
                            |> List.fold
                                (fun seenOptional alternative ->
                                    let seenOptional = checkOrder seenOptional alternative
                                    seenOptional || not (Item.arguments alternative).IsEmpty
                                )
                                seenOptional
                        | Item.Option _
                        | Item.Rest _ -> seenOptional
                    )
                    seenOptional

            checkOrder false items |> ignore

        let checkLeaf path (items: Item list) reservesVersion =
            checkNames path (Item.options items) globalOptions reservesVersion
            checkPositionals path items

            let positionalNames =
                Item.flatten items
                |> List.choose (
                    function
                    | Item.Argument metadata -> Some metadata.Name
                    | Item.Rest name -> Some name
                    | _ -> None
                )

            for name in positionalNames |> List.distinct do
                if String.IsNullOrWhiteSpace name then
                    report path (CliProblemKind.InvalidArgumentName name)

            for name in duplicates positionalNames do
                if not (String.IsNullOrWhiteSpace name) then
                    report path (CliProblemKind.DuplicateArgument name)

            for argument in Item.arguments items do
                for mistake in argument.ValueMistakes |> List.distinct do
                    report path (CliProblemKind.InvalidValue(argument.Name, mistake))

        let rec checkGroup path (commands: Command<'Command> list) =
            let names =
                commands |> List.collect (fun command -> command.Name :: command.Aliases)

            for name in names do
                if
                    String.IsNullOrWhiteSpace name
                    || name.StartsWith("-", System.StringComparison.Ordinal)
                    || name.Contains " "
                then
                    report path (CliProblemKind.InvalidCommandName name)

            for name in duplicates names do
                report path (CliProblemKind.DuplicateCommand name)

            match commands |> List.filter _.IsDefault with
            | _ :: _ :: _ as defaults ->
                report path (CliProblemKind.MultipleDefaultCommands(defaults |> List.map _.Name))
            | _ -> ()

            if List.isEmpty path then
                for name in names do
                    if
                        name = "completion"
                        || name = "__complete"
                        || (cli.HelpCommand && name = "help")
                    then
                        report path (CliProblemKind.ReservedCommand name)

            for command in commands do
                let commandPath = path @ [ command.Name ]

                match command.Node with
                | Node.Leaf args -> checkLeaf commandPath args.Items false
                | Node.Group [] -> report commandPath CliProblemKind.EmptyGroup
                | Node.Group children -> checkGroup commandPath children

        if String.IsNullOrWhiteSpace cli.Name then
            report [] (CliProblemKind.InvalidCliName cli.Name)

        checkNames [] globalOptions [] cli.Version.IsSome

        for argument in Item.arguments cli.Globals.Items do
            report [] (CliProblemKind.GlobalArgument argument.Name)

        match Item.rest cli.Globals.Items with
        | Some name -> report [] (CliProblemKind.GlobalArgument name)
        | None -> ()

        match cli.Root with
        | Node.Group commands -> checkGroup [] commands
        | Node.Leaf args -> checkLeaf [] args.Items cli.Version.IsSome

        List.ofSeq problems

    /// <summary>
    /// Runs a CLI with a runtime and gives the exit code.
    ///
    /// The function writes help, version, completion output and error reports with the runtime. For a parsed command, it calls <c>handler</c>.
    /// </summary>
    /// <param name="runtime">The runtime that gives the environment and writes the output.</param>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="handler">The function that runs the parsed command and gives its exit code. It receives the token of the runtime.</param>
    /// <param name="cli">The CLI.</param>
    let runWith
        (runtime: CliRuntime)
        (arguments: string seq)
        (handler: 'Globals -> 'Command -> CancellationToken -> Task<int>)
        (cli: Cli<'Globals, 'Command>)
        : Task<int>
        =
        task {
            let codes = runtime.ExitCodes
            let arguments = List.ofSeq arguments

            let cancelled () =
                runtime.CancellationToken.IsCancellationRequested

            try
                let problems =
                    if runtime.Verify then
                        verify cli
                    else
                        []

                match problems with
                | _ :: _ ->
                    for problem in problems do
                        runtime.Error(
                            runtime.ErrorStyle.Error "error:"
                            + " "
                            + CliProblem.message cli.Name problem
                        )

                    return codes.HandlerFailure
                | [] ->
                    match parse runtime.Environment arguments cli with
                    | Ok(CliResult.Parsed(globals, command)) ->
                        for message in Report.deprecations cli arguments do
                            runtime.Error(Report.warning runtime.ErrorStyle message)

                        let! code = handler globals command runtime.CancellationToken

                        // A handler can also return normally after Ctrl+C.
                        if cancelled () then
                            return codes.Interrupted
                        else
                            return code
                    | Ok(CliResult.ShowHelp(path, detail)) ->
                        runtime.Out(
                            Help.page cli detail path
                            |> Help.renderWith runtime.OutStyle runtime.Width
                        )

                        return codes.Success
                    | Ok(CliResult.ShowVersion version) ->
                        runtime.Out version
                        return codes.Success
                    | Ok(CliResult.ShowCompletionScript(shell, commandName)) ->
                        runtime.Out((Completion.script shell commandName).TrimEnd '\n')

                        if runtime.OutIsTerminal then
                            let style = runtime.ErrorStyle
                            let invocation = CompletionInstall.invocation cli.Name shell commandName

                            runtime.Error(
                                [
                                    ""
                                    style.Heading "Try it in this shell:"
                                    "  " + CompletionInstall.tryIt shell invocation
                                    ""
                                    style.Heading "Install it:"
                                    for step in CompletionInstall.steps shell invocation commandName do
                                        "  " + step
                                ]
                                |> String.concat "\n"
                            )

                        return codes.Success
                    | Ok(CliResult.Complete words) ->
                        runtime.Out(Completion.answer cli words)
                        return codes.Success
                    | Error errors ->
                        runtime.Error(
                            Report.create cli arguments errors
                            |> Report.renderWith runtime.ErrorStyle
                        )

                        return codes.UsageError
            with error ->
                let isInterrupted = cancelled ()

                if not (isInterrupted && CliProcess.isCancellation error) then
                    runtime.Error(
                        runtime.ErrorStyle.Error "error:"
                        + " "
                        + CliProcess.describe runtime.Verify error
                    )

                if isInterrupted then
                    return codes.Interrupted
                else
                    return codes.HandlerFailure
        }

    let private interruptGracePeriod = TimeSpan.FromSeconds 5.0

    let private runInProcess
        (observesCancellation: bool)
        (arguments: string seq)
        (handler: 'Globals -> 'Command -> CancellationToken -> Task<int>)
        (cli: Cli<'Globals, 'Command>)
        : int
        =
        let cancellation = new CancellationTokenSource()

        let runtime =
            { CliRuntime.system () with
                CancellationToken = cancellation.Token
            }

        let interrupted = runtime.ExitCodes.Interrupted

        let cancelExit = ref ignore

        let interrupt () =
            if observesCancellation && not cancellation.IsCancellationRequested then
                // Cancel runs callbacks of the handler, which can block or throw.
                cancelExit.Value <- CliProcess.exitAfter interruptGracePeriod interrupted

                try
                    cancellation.Cancel()
                with _ ->
                    ()
            else
                CliProcess.exitNow interrupted

        // Without a listener, Node.js stops the process even when a synchronous handler blocks the event loop.
        let needsListener =
            observesCancellation || not (Compiler.isJavaScript || Compiler.isTypeScript)

        let removeListener =
            if needsListener then
                CliProcess.onInterrupt interrupt
            else
                ignore

        let cleanUp () =
            removeListener ()
            cancelExit.Value()

        runWith runtime arguments handler cli
        |> CliProcess.waitFor cleanUp runtime.ExitCodes.HandlerFailure

    /// <summary>
    /// Runs a CLI in the process and gives the exit code for <c>main</c>.
    ///
    /// Ctrl+C cancels the token of the handler. A second Ctrl+C, or the end of the grace period, stops the process.
    /// On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
    /// </summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="handler">The function that runs the parsed command and gives its exit code. It receives the token that Ctrl+C cancels.</param>
    /// <param name="cli">The CLI.</param>
    let runTask
        (arguments: string seq)
        (handler: 'Globals -> 'Command -> CancellationToken -> Task<int>)
        (cli: Cli<'Globals, 'Command>)
        : int
        =
        runInProcess true arguments handler cli

    /// <summary>
    /// Runs a CLI in the process with a synchronous handler and gives the exit code for <c>main</c>.
    ///
    /// Ctrl+C stops the process immediately.
    /// On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
    /// </summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="handler">The function that runs the parsed command and gives its exit code.</param>
    /// <param name="cli">The CLI.</param>
    let run
        (arguments: string seq)
        (handler: 'Globals -> 'Command -> int)
        (cli: Cli<'Globals, 'Command>)
        : int
        =
        runInProcess
            false
            arguments
            (fun globals command _ -> Task.FromResult(handler globals command))
            cli

    /// <summary>
    /// Runs a CLI in the process with an <c>Async</c> handler and gives the exit code for <c>main</c>.
    ///
    /// Ctrl+C cancels the workflow. A second Ctrl+C, or the end of the grace period, stops the process.
    /// On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
    /// </summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="handler">The function that runs the parsed command and gives its exit code.</param>
    /// <param name="cli">The CLI.</param>
    let runAsync
        (arguments: string seq)
        (handler: 'Globals -> 'Command -> Async<int>)
        (cli: Cli<'Globals, 'Command>)
        : int
        =
        runInProcess
            true
            arguments
            (fun globals command cancellationToken ->
                if Compiler.isJavaScript || Compiler.isTypeScript then
                    // Fable compiles Task to a promise.
                    Async.StartAsPromise(handler globals command, cancellationToken)
                    |> unbox<Task<int>>
                else
                    Async.StartAsTask(
                        handler globals command,
                        cancellationToken = cancellationToken
                    )
            )
            cli

    /// <summary>
    /// Runs a CLI whose commands have handlers from <c>Command.handle</c>, and gives the exit code for <c>main</c>.
    ///
    /// Ctrl+C cancels the token of the handler, as <c>Cli.runTask</c> does.
    ///
    /// On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
    /// </summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="cli">The CLI. Each command gives its handler.</param>
    let runHandlers
        (arguments: string seq)
        (cli: Cli<'Globals, 'Globals -> CancellationToken -> Task<int>>)
        : int
        =
        runInProcess
            true
            arguments
            (fun globals handler cancellationToken -> handler globals cancellationToken)
            cli
