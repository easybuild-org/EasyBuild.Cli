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

    let private target (command: BuiltInCommand) =
        match command with
        | BuiltInCommand.Help -> Target.HelpCommand
        | BuiltInCommand.Completion -> Target.CompletionCommand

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
        let (|RootCommand|_|) (token: Token) =
            BuiltIn.tryRootCommand hasHelpCommand token.Text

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

            let final reversedPending target rest =
                Choice2Of2(finish namesCommand path chain reversedPending target rest)

            let stop reversedPending reason rest =
                final reversedPending (Target.Group(commands, reason)) rest

            let rec optionsOf (commands: Command<'Command> list) =
                commands
                |> List.collect (fun command ->
                    match command.Node with
                    | Node.Leaf args -> Item.options args.Items
                    | Node.Group children -> optionsOf children
                )

            let defaultOptions = defaultCommand |> Option.toList |> optionsOf

            // Before the command name, an option of any command that takes a value takes it.
            let options =
                globalOptions
                @ (optionsOf commands
                   |> List.sortBy (fun metadata ->
                       metadata.Placeholder.IsNone || metadata.ImplicitValue.IsSome
                   ))

            let isAmong (options: OptionMetadata list) (metadata: OptionMetadata) =
                options |> List.exists (fun other -> other.Long = metadata.Long)

            let isCommandName (token: Token) =
                commands |> List.exists (Command.matches token.Text)

            let accepts (metadata: OptionMetadata) (value: Token) =
                match value with
                | _ when isAmong globalOptions metadata -> true
                | RootCommand _ when isRoot -> false
                | _ -> not (isCommandName value || Tokenizer.isOption value.Text)

            let (|OptionStep|_|) (tokens: Token list) =
                match Shape.step options accepts tokens with
                | Some({
                           Shape = Shape.Option option
                       } as step) -> Some(option, step.Token :: Option.toList step.Value, step.Rest)
                | _ -> None

            let rec namesCommandAhead (tokens: Token list) =
                match tokens with
                | [] -> false
                | OptionStep(option, _, rest) ->
                    match option.Rest with
                    | Some metadata when
                        isAmong globalOptions metadata
                        || List.exists
                            (fun other -> LanguagePrimitives.PhysicalEquality other metadata)
                            defaultOptions
                        ->
                        false
                    | _ -> namesCommandAhead rest
                | RootCommand _ :: _ when isRoot -> true
                | token :: _ -> isCommandName token

            let commandAhead = lazy (namesCommandAhead tokens)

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
                | token :: rest when BuiltIn.isHelpAmong globalOptions token.Text ->
                    stop reversedPending (GroupStop.Help token) rest
                | token :: rest when
                    BuiltIn.allowsVersion hasVersion namesCommand
                    && token.Text = BuiltIn.optionName BuiltInOption.Version
                    ->
                    final reversedPending Target.Version rest
                | token :: rest when token.Text = "--" ->
                    orDefault
                        reversedPending
                        tokens
                        (fun () -> stop reversedPending (GroupStop.DoubleDash token) rest)
                | OptionStep(option, taken, rest) ->
                    let pending = List.rev taken @ reversedPending

                    match option.Rest, defaultCommand with
                    // A rest option takes all the tokens, so no command name can follow.
                    | Some metadata, _ when isAmong globalOptions metadata ->
                        scan (List.rev rest @ pending) []
                    | _ when
                        option.Unknown.IsEmpty && List.forall (isAmong globalOptions) option.Known
                        ->
                        scan pending rest
                    | _, Some command when not commandAhead.Value ->
                        Choice1Of2(command, false, reversedPending, tokens)
                    // An option of a command can come before the command name. Step 2 reports it when it is unknown.
                    | _ -> scan pending rest
                | RootCommand command :: rest when isRoot ->
                    final reversedPending (target command) rest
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
        | Node.Leaf _, RootCommand command :: rest -> finish false [] [] [] (target command) rest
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
