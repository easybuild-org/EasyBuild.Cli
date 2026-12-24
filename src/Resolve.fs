namespace EasyBuild.Cli

open EasyBuild.Cli.Advanced

[<RequireQualifiedAccess>]
type internal GroupStop =
    /// The command line ends before a command name.
    | End
    | Help of Token
    | DoubleDash of Token
    | Unknown of Token

[<RequireQualifiedAccess; NoComparison; NoEquality>]
type internal Target<'Command> =
    | Leaf of command: Command<'Command> option * args: Args<'Command>
    | Group of commands: Command<'Command> list * stop: GroupStop
    | CompletionCommand
    | HelpCommand
    | Version

/// Parsing step 1 of 3. See <c>Tokenizer</c>.
[<NoComparison; NoEquality>]
type internal Resolution<'Command> =
    {
        Path: string list
        Commands: Command<'Command> list
        Target: Target<'Command>
        /// The options before the command name, with their values.
        Pending: Token list
        /// The tokens after the command name.
        Rest: Token list
        /// False when the command line enters only default commands.
        NamesCommand: bool
    }

module internal Resolve =

    let tokens (arguments: string list) : Token list =
        arguments
        |> List.mapi (fun index text ->
            {
                Text = text
                Source = Source.CommandLine index
                OptionSource = Source.CommandLine index
            }
        )

    let resolve
        (globalOptions: OptionMetadata list)
        (hasVersion: bool)
        (hasHelpCommand: bool)
        // False for help and completion, which need the group and not its default command.
        (followDefaultAtEnd: bool)
        (root: Node<'Command>)
        (tokens: Token list)
        : Resolution<'Command>
        =
        // The path has the main names of the commands, not their aliases.
        let finish namesCommand path chain reversedPending target rest =
            {
                Path = path
                Commands = chain
                Target = target
                Pending = List.rev reversedPending
                Rest = rest
                NamesCommand = namesCommand
            }

        let rec group
            namesCommand
            path
            chain
            (commands: Command<'Command> list)
            reversedPending
            tokens
            =
            let isRoot = List.isEmpty path
            let defaultCommand = commands |> List.tryFind _.IsDefault

            let stop reversedPending reason rest =
                Choice2Of2(
                    finish
                        namesCommand
                        path
                        chain
                        reversedPending
                        (Target.Group(commands, reason))
                        rest
                )

            let rec optionsOf (commands: Command<'Command> list) =
                commands
                |> List.collect (fun command ->
                    match command.Node with
                    | Node.Leaf args -> Item.options args.Items
                    | Node.Group children -> optionsOf children
                )

            let commandOptions = lazy (optionsOf commands)
            let defaultOptions = lazy (defaultCommand |> Option.toList |> optionsOf)

            let isCommandName (token: Token) =
                commands |> List.exists (Command.matches token.Text)

            let isCommandOptionValue (value: Token) =
                not (isCommandName value || Tokenizer.isOption value.Text)

            let rec namesCommandAhead (tokens: Token list) =
                match tokens with
                | [] -> false
                | token :: _ when token.Text = "--" -> false
                | token :: _ when
                    (Tokenizer.restOption (globalOptions @ defaultOptions.Value) token.Text).IsSome
                    ->
                    false
                | token :: rest when
                    Tokenizer.isOption token.Text && Tokenizer.isOptionOf globalOptions token.Text
                    ->
                    match Tokenizer.optionTakingValue globalOptions token.Text, rest with
                    | Some _, _ :: afterValue -> namesCommandAhead afterValue
                    | _ -> namesCommandAhead rest
                | token :: rest when Tokenizer.isOption token.Text ->
                    match Tokenizer.optionTakingValue commandOptions.Value token.Text, rest with
                    | Some _, value :: afterValue when isCommandOptionValue value ->
                        namesCommandAhead afterValue
                    | _ -> namesCommandAhead rest
                | token :: _ -> isCommandName token

            // Once a command name is ahead, it stays ahead for the options after this one.
            let commandAhead = ref false

            let orDefault reversedPending tokens otherwise =
                match defaultCommand with
                | Some command -> Choice1Of2(command, false, reversedPending, tokens)
                | None -> otherwise ()

            // Choice1Of2 enters a command, Choice2Of2 is the final result.
            let rec scan reversedPending (tokens: Token list) =
                match tokens with
                | [] when followDefaultAtEnd ->
                    orDefault reversedPending [] (fun () -> stop reversedPending GroupStop.End [])
                | [] -> stop reversedPending GroupStop.End []
                | token :: rest when
                    token.Text = "--help" || Tokenizer.isShortHelp globalOptions token.Text
                    ->
                    stop reversedPending (GroupStop.Help token) rest
                | token :: rest when not namesCommand && hasVersion && token.Text = "--version" ->
                    Choice2Of2(finish namesCommand path chain reversedPending Target.Version rest)
                | token :: rest when token.Text = "--" ->
                    orDefault
                        reversedPending
                        tokens
                        (fun () -> stop reversedPending (GroupStop.DoubleDash token) rest)
                | token :: rest when (Tokenizer.restOption globalOptions token.Text).IsSome ->
                    // A rest option takes all the tokens, so no command name can follow.
                    scan (List.rev rest @ token :: reversedPending) []
                | token :: rest when
                    Tokenizer.isOption token.Text && Tokenizer.isOptionOf globalOptions token.Text
                    ->
                    match Tokenizer.optionTakingValue globalOptions token.Text, rest with
                    | Some _, value :: afterValue ->
                        scan (value :: token :: reversedPending) afterValue
                    | _ -> scan (token :: reversedPending) rest
                | token :: rest when Tokenizer.isOption token.Text ->
                    match defaultCommand with
                    | Some command when not commandAhead.Value && not (namesCommandAhead tokens) ->
                        Choice1Of2(command, false, reversedPending, tokens)
                    // An option of a command can come before the command name. Step 2 reports it when it is unknown.
                    | _ ->
                        commandAhead.Value <- true

                        match Tokenizer.optionTakingValue commandOptions.Value token.Text, rest with
                        | Some _, value :: afterValue when isCommandOptionValue value ->
                            scan (value :: token :: reversedPending) afterValue
                        | _ -> scan (token :: reversedPending) rest
                | token :: rest when isRoot && token.Text = "completion" ->
                    Choice2Of2(
                        finish namesCommand path chain reversedPending Target.CompletionCommand rest
                    )
                | token :: rest when isRoot && hasHelpCommand && token.Text = "help" ->
                    Choice2Of2(
                        finish namesCommand path chain reversedPending Target.HelpCommand rest
                    )
                | token :: rest ->
                    match commands |> List.tryFind (Command.matches token.Text) with
                    // A command name is consumed. The default command also receives the current token.
                    | Some command -> Choice1Of2(command, true, reversedPending, rest)
                    | None ->
                        orDefault
                            reversedPending
                            tokens
                            (fun () -> stop reversedPending (GroupStop.Unknown token) rest)

            match scan reversedPending tokens with
            | Choice1Of2(command, named, reversedPending, rest) ->
                enter (namesCommand || named) path chain command reversedPending rest
            | Choice2Of2 resolution -> resolution

        and enter namesCommand path chain (command: Command<'Command>) reversedPending rest =
            let path = path @ [ command.Name ]
            let chain = chain @ [ command ]

            match command.Node with
            | Node.Group children -> group namesCommand path chain children reversedPending rest
            | Node.Leaf args ->
                finish
                    namesCommand
                    path
                    chain
                    reversedPending
                    (Target.Leaf(Some command, args))
                    rest

        match root, tokens with
        | Node.Leaf _, first :: rest when first.Text = "completion" ->
            finish false [] [] [] Target.CompletionCommand rest
        | Node.Leaf _, first :: rest when hasHelpCommand && first.Text = "help" ->
            finish false [] [] [] Target.HelpCommand rest
        | Node.Leaf args, _ -> finish false [] [] [] (Target.Leaf(None, args)) tokens
        | Node.Group commands, _ -> group false [] [] commands [] tokens

    /// The default command. When it is a group, the default command of that group.
    let rec defaultLeaf
        (commands: Command<'Command> list)
        : (Command<'Command> * Args<'Command>) option
        =
        commands
        |> List.tryFind _.IsDefault
        |> Option.bind (fun command ->
            match command.Node with
            | Node.Leaf args -> Some(command, args)
            | Node.Group children -> defaultLeaf children
        )

    /// Follows command names only. The tokens in the result are those that name no command.
    let rec helpTopic
        (path: string list)
        (node: Node<'Command>)
        (tokens: Token list)
        : string list * Node<'Command> * Token list
        =
        match node, tokens with
        | Node.Group commands, token :: rest ->
            match commands |> List.tryFind (Command.matches token.Text) with
            | Some command -> helpTopic (path @ [ command.Name ]) command.Node rest
            | None -> path, node, tokens
        | _ -> path, node, tokens

    let commandPath (resolution: Resolution<'Command>) : string list =
        match resolution.Target with
        | Target.CompletionCommand -> [ "completion" ]
        | _ -> resolution.Path
