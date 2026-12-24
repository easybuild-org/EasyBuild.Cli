module internal EasyBuild.Cli.Parse

open System
open EasyBuild.Cli.Advanced

type private Context<'Globals, 'Command> =
    {
        Cli: Cli<'Globals, 'Command>
        Environment: string -> string option
        GlobalOptions: OptionMetadata list
    }

let private helpDetail (text: string) =
    if text = BuiltIn.optionName BuiltInOption.Help then
        HelpDetail.Long
    else
        HelpDetail.Short

let private position (error: CliError) =
    match error.Source with
    | Some(Source.CommandLine index) -> index
    // An error without a token comes last.
    | _ -> System.Int32.MaxValue

let private combine (errors: CliError list) (result: Result<'Value, CliError list>) =
    match errors, result with
    | [], Ok value -> Ok value
    | errors, Error runErrors -> Error(errors @ runErrors)
    | errors, Ok _ -> Error errors

// Finds a built-in option such as --help. It skips the values of options and the tokens after --.
let private scanOptions
    (options: OptionMetadata list)
    stopAtFirstPositional
    (pick: string -> 'Found option)
    rest
    =
    let rec scan (tokens: Token list) =
        match Shape.step options Shape.anyValue tokens with
        | None
        | Some {
                   Shape = Shape.DoubleDash
               } -> None
        | Some({
                   Shape = Shape.Option option
               } as step) ->
            match pick step.Token.Text with
            | Some found -> Some found
            | None when option.Rest.IsSome -> None
            | None -> scan step.Rest
        | Some _ when stopAtFirstPositional -> None
        | Some step -> scan step.Rest

    scan rest

// app --port build: the value of a command option cannot come from after the command name.
let private withoutMisplaced
    (globalOptions: OptionMetadata list)
    (options: OptionMetadata list)
    (pending: Token list)
    =
    let isGlobal (metadata: OptionMetadata) =
        globalOptions |> List.exists (fun other -> other.Long = metadata.Long)

    // Resolve takes no option as the value of a command option.
    let accepts (metadata: OptionMetadata) (value: Token) =
        isGlobal metadata || not (Tokenizer.isOption value.Text)

    let rec loop kept errors blamed (tokens: Token list) =
        match Shape.step options accepts tokens with
        | None -> List.rev kept, List.rev errors, blamed
        | Some {
                   Shape = Shape.Option {
                                            Rest = Some metadata
                                        }
               } when isGlobal metadata -> List.rev kept @ tokens, List.rev errors, blamed
        | Some({
                   Token = token
                   Shape = Shape.Option {
                                            TakesNext = Some metadata
                                        }
               } as step) when not (isGlobal metadata) ->
            let name =
                if token.Text.StartsWith("--", System.StringComparison.Ordinal) then
                    token.Text
                else
                    "-" + token.Text.Substring(token.Text.Length - 1)

            let error =
                CliError.create
                    (CliErrorKind.MissingOptionValue(name, metadata.Placeholder.Value))
                    (Some token.Source)

            let kept =
                if
                    token.Text.StartsWith("--", System.StringComparison.Ordinal)
                    || token.Text.Length = 2
                then
                    kept
                else
                    { token with
                        Text = token.Text.Substring(0, token.Text.Length - 1)
                    }
                    :: kept

            loop kept (error :: errors) (metadata.Long :: blamed) step.Rest
        | Some step -> loop (Option.toList step.Value @ step.Token :: kept) errors blamed step.Rest

    loop [] [] [] pending

let private builtInOptions (cli: Cli<'Globals, 'Command>) namesCommand =
    BuiltIn.options cli.Version.IsSome namesCommand |> List.map BuiltIn.optionName

let deprecations (cli: Cli<'Globals, 'Command>) (resolution: Resolution<'Command>) : string list =
    let commandWarnings =
        resolution.Commands
        |> List.mapi (fun index command -> index, command)
        |> List.choose (fun (index, command) ->
            command.Deprecated
            |> Option.map (fun message ->
                let fullName = String.Join(" ", cli.Name :: List.take (index + 1) resolution.Path)

                $"'{fullName}' is deprecated: {message}"
            )
        )

    let optionWarnings =
        let items, stopAtFirstPositional, tokens =
            match resolution.Target with
            | Target.Leaf(command, args) ->
                let stopAtFirstPositional = command |> Option.exists _.StopAtFirstPositional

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

let private leaf
    (context: Context<'Globals, 'Command>)
    path
    namesCommand
    stopAtFirstPositional
    (args: Args<'Command>)
    pending
    rest
    warnings
    =
    let cli = context.Cli
    let options = context.GlobalOptions @ Item.options args.Items

    let builtIn (text: string) =
        if BuiltIn.isHelpAmong options text then
            Some(CliResult.ShowHelp(path, helpDetail text))
        elif
            BuiltIn.allowsVersion cli.Version.IsSome namesCommand
            && text = BuiltIn.optionName BuiltInOption.Version
        then
            Some(CliResult.ShowVersion cli.Version.Value)
        else
            None

    // --help wins over usage errors.
    match
        scanOptions options stopAtFirstPositional builtIn pending
        |> Option.orElseWith (fun () -> scanOptions options stopAtFirstPositional builtIn rest)
    with
    | Some result -> Ok result
    | None ->
        let pending, misplaced, misplacedBlamed =
            withoutMisplaced context.GlobalOptions options pending

        let tokenized =
            Tokenizer.tokenize
                context.Environment
                cli.Configuration
                stopAtFirstPositional
                (builtInOptions cli namesCommand)
                (cli.Globals.Items @ args.Items)
                (pending @ rest)

        let errors = misplaced @ tokenized.Errors

        // A required option with a typo or without its value is also missing: only the first error is useful.
        let blamed = misplacedBlamed @ tokenized.Blamed

        let runErrors (result: Result<'Value, CliError list>) =
            result
            |> Result.mapError (
                List.filter (fun error ->
                    let isUncertain =
                        error.Source
                        |> Option.exists (fun source -> List.contains source tokenized.Uncertain)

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
        |> Result.map (fun (globals, command) -> CliResult.Parsed(globals, command, warnings))

let private afterPending
    (context: Context<'Globals, 'Command>)
    namesCommand
    pending
    (run: unit -> Result<CliResult<'Globals, 'Command>, CliError list>)
    =
    let cli = context.Cli

    let tokenized =
        Tokenizer.tokenize
            context.Environment
            cli.Configuration
            false
            (builtInOptions cli namesCommand)
            cli.Globals.Items
            pending

    match tokenized.Errors with
    | [] -> run ()
    | errors -> Error errors

let private completionCommand (cli: Cli<'Globals, 'Command>) (rest: Token list) =
    let help (text: string) =
        if BuiltIn.isHelp text then
            Some(helpDetail text)
        else
            None

    match scanOptions (Item.options CompletionCommand.args.Items) false help rest with
    | Some detail -> Ok(CliResult.ShowHelp([ "completion" ], detail))
    | None ->
        let tokenized =
            Tokenizer.tokenize
                (fun _ -> None)
                (fun _ -> None)
                false
                [ BuiltIn.optionName BuiltInOption.Help ]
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
                            (CliErrorKind.MissingRequiredOption("--as", "<NAME>", None, None))
                            None
                    ]
            | None -> Ok(CliResult.ShowCompletionScript(shell, cli.Name))
        )

let private unknownCommand
    (cli: Cli<'Globals, 'Command>)
    path
    (commands: Command<'Command> list)
    (token: Token)
    =
    let names =
        [
            for command in commands do
                if not command.Hidden then
                    command.Name
            if List.isEmpty path then
                for command in BuiltIn.rootCommands cli.HelpCommand do
                    BuiltIn.commandName command
        ]

    Error
        [
            CliError.create
                (CliErrorKind.UnknownCommand(token.Text, Suggest.closest names token.Text))
                (Some token.Source)
        ]

let private helpCommand (cli: Cli<'Globals, 'Command>) (rest: Token list) =
    let words = rest |> List.filter (fun token -> not (BuiltIn.isHelp token.Text))

    match Resolve.helpTopic [] cli.Root words with
    | path, _, [] -> Ok(CliResult.ShowHelp(path, HelpDetail.Long))
    | [], _, [ token ] when token.Text = "help" -> Ok(CliResult.ShowHelp([], HelpDetail.Long))
    | [], _, token :: _ when token.Text = "completion" ->
        Ok(CliResult.ShowHelp([ "completion" ], HelpDetail.Long))
    | _, _, token :: _ when Tokenizer.isOption token.Text ->
        Error [ CliError.create (CliErrorKind.UnknownOption(token.Text, None)) (Some token.Source) ]
    | path, Node.Group commands, token :: _ -> unknownCommand cli path commands token
    | _, Node.Leaf _, token :: _ ->
        Error [ CliError.create (CliErrorKind.UnexpectedArgument token.Text) (Some token.Source) ]

let commandLine
    (environment: string -> string option)
    (arguments: string seq)
    (cli: Cli<'Globals, 'Command>)
    : Result<CliResult<'Globals, 'Command>, CliError list>
    =
    let globalOptions = Item.options cli.Globals.Items

    let context =
        {
            Cli = cli
            Environment = environment
            GlobalOptions = globalOptions
        }

    let tokens = arguments |> List.ofSeq |> Resolve.tokens

    let result =
        match tokens with
        | first :: rest when first.Text = BuiltIn.completeCommand ->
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
            let afterPending = afterPending context resolution.NamesCommand pending

            match resolution.Target with
            | Target.Version -> Ok(CliResult.ShowVersion cli.Version.Value)
            | Target.CompletionCommand ->
                afterPending (fun () -> completionCommand cli resolution.Rest)
            | Target.HelpCommand -> afterPending (fun () -> helpCommand cli resolution.Rest)
            | Target.Group(_, GroupStop.End) ->
                afterPending (fun () -> Ok(CliResult.ShowHelp(path, HelpDetail.Short)))
            | Target.Group(_, GroupStop.Help token) ->
                Ok(CliResult.ShowHelp(path, helpDetail token.Text))
            | Target.Group(_, GroupStop.DoubleDash token) ->
                Error [ CliError.create CliErrorKind.MissingCommand (Some token.Source) ]
            | Target.Group(commands, GroupStop.Unknown token) ->
                unknownCommand cli path commands token
            | Target.Leaf(command, args) ->
                let stopAtFirstPositional = command |> Option.exists _.StopAtFirstPositional

                leaf
                    context
                    path
                    resolution.NamesCommand
                    stopAtFirstPositional
                    args
                    pending
                    resolution.Rest
                    (deprecations cli resolution)

    result
    |> Result.mapError (
        List.sortWith (fun first second -> compare (position first) (position second))
    )
