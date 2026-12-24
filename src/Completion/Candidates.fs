module internal EasyBuild.Cli.Candidates

open System
open EasyBuild.Cli.Advanced

let private candidate (label: string) (description: string) : CompletionCandidate =
    {
        Label = label
        Description = Description.firstParagraph description
    }

let private startingWith (current: string) (candidates: CompletionCandidate list) =
    candidates
    |> List.filter (fun candidate -> candidate.Label.StartsWith(current, StringComparison.Ordinal))

let private noFiles (candidates: CompletionCandidate list) : CompletionResult =
    {
        Candidates = candidates
        Directive = CompletionDirective.NoFiles
        PathPrefix = ""
    }

// An exception must not reach the shell at each Tab.
let private suggestions
    (complete: string -> CompletionCandidate list)
    (current: string)
    : CompletionCandidate list
    =
    try
        complete current
        |> List.filter (fun suggestion -> not (String.exists Char.IsControl suggestion.Label))
    with _ ->
        []

let private values
    (choices: string list)
    (complete: (string -> CompletionCandidate list) option)
    (hint: ValueHint)
    (pathCompletion: (string -> PathCompletion) option)
    (current: string)
    : CompletionResult
    =
    let paths () =
        let path: PathCompletion =
            match pathCompletion with
            | Some pathCompletion -> pathCompletion current
            | None ->
                {
                    Hint = hint
                    Prefix = ""
                }

        {
            Candidates = []
            Directive =
                match path.Hint with
                | ValueHint.File -> CompletionDirective.Files
                | ValueHint.Directory -> CompletionDirective.Directories
                | ValueHint.Any -> CompletionDirective.NoFiles
            PathPrefix =
                match path.Hint with
                | ValueHint.Any -> ""
                | _ -> path.Prefix
        }

    match choices, complete with
    | _ :: _, _ ->
        choices
        |> List.map (fun choice -> candidate choice "")
        |> startingWith current
        |> noFiles
    | [], Some complete ->
        match
            suggestions complete current
            |> List.map (fun suggestion ->
                candidate
                    suggestion.Label
                    (suggestion.Description |> Option.ofObj |> Option.defaultValue "")
            )
            |> startingWith current
        with
        | [] when pathCompletion.IsSome -> paths ()
        | candidates -> noFiles candidates
    | [], None -> paths ()

let private optionValues (metadata: OptionMetadata) (current: string) : CompletionResult =
    values metadata.Choices metadata.Complete metadata.Hint metadata.PathCompletion current

/// The tokens after a rest option are often a command, so the shell completes them when the value has no candidates.
let private restValues (metadata: OptionMetadata) (current: string) : CompletionResult =
    match optionValues metadata current with
    | {
          Candidates = []
          Directive = CompletionDirective.NoFiles
      } as result ->
        { result with
            Directive = CompletionDirective.Default
        }
    | result -> result

/// The main names of the options in a token.
let private optionsIn (options: OptionMetadata list) (token: string) : string list =
    let long (name: string) =
        options |> List.tryFind (OptionMetadata.hasName name) |> Option.map _.Long

    if token.StartsWith("--", StringComparison.Ordinal) then
        let name = token.Split('=').[0]

        match long name with
        | Some long -> [ long ]
        | None when name.StartsWith("--no-", StringComparison.Ordinal) ->
            long ("--" + name.Substring 5) |> Option.toList
        | None -> []
    else
        let rec shorts (index: int) (found: string list) =
            if index >= token.Length then
                found
            else
                match OptionMetadata.tryFindShort token.[index] options with
                // p in -vp80: the value follows
                | Some metadata when metadata.Placeholder.IsSome -> metadata.Long :: found
                | Some metadata -> shorts (index + 1) (metadata.Long :: found)
                | None -> shorts (index + 1) found

        shorts 1 []

/// What the tokens before the cursor say about the word to complete.
type private Context =
    {
        /// The main names of the options on the command line.
        Used: Set<string>
        /// The option that takes the word as its value.
        Option: OptionMetadata option
        /// The option that takes all the words after it.
        RestOption: OptionMetadata option
        /// The number of positional values.
        Operands: int
        /// True when the word cannot be an option.
        OnlyOperands: bool
    }

let private context
    (options: OptionMetadata list)
    (stopAtFirstPositional: bool)
    (tokens: string list)
    : Context
    =
    let rec loop (context: Context) (tokens: string list) =
        match tokens with
        | [] -> context
        | "--" :: rest ->
            { context with
                Operands = context.Operands + rest.Length
                OnlyOperands = true
            }
        | token :: rest when Tokenizer.isOption token ->
            let context =
                { context with
                    Used =
                        (context.Used, optionsIn options token)
                        ||> List.fold (fun used name -> used.Add name)
                }

            match
                Tokenizer.restOption options token, Tokenizer.optionTakingValue options token, rest
            with
            | Some metadata, _, _ ->
                { context with
                    RestOption = Some metadata
                }
            | None, Some metadata, [] ->
                { context with
                    Option = Some metadata
                }
            | None, Some _, _ :: afterValue -> loop context afterValue
            | None, None, _ -> loop context rest
        | _ :: rest when stopAtFirstPositional ->
            { context with
                Operands = context.Operands + 1 + rest.Length
                OnlyOperands = true
            }
        | _ :: rest ->
            loop
                { context with
                    Operands = context.Operands + 1
                }
                rest

    loop
        {
            Used = Set.empty
            Option = None
            RestOption = None
            Operands = 0
            OnlyOperands = false
        }
        tokens

/// When one alternative of <c>Args.oneOf</c> is in use, the others are not offered.
let rec private available (used: Set<string>) (items: Item list) : Item list =
    items
    |> List.collect (
        function
        | Item.Exclusive alternatives ->
            let chosen =
                alternatives
                |> List.filter (fun alternative ->
                    Item.flatten alternative |> List.choose Item.key |> List.exists used.Contains
                )

            match chosen with
            | [] -> alternatives |> List.collect (available used)
            | chosen -> chosen |> List.collect (available used)
        | Item.AllOrNone children
        | Item.Section(_, children) -> available used children
        | item -> [ item ]
    )

let private optionCandidates
    (options: OptionMetadata list)
    (used: Set<string>)
    (builtIns: CompletionCandidate list)
    (current: string)
    : CompletionResult
    =
    let fromOptions =
        options
        |> List.filter (fun metadata ->
            not metadata.Hidden
            && (metadata.Repeatable || not (used.Contains metadata.Long))
        )
        |> List.collect (fun metadata ->
            // The first name that matches: an alias is offered only when the main name does not match.
            let matching (names: string list) =
                names
                |> List.tryFind (fun name -> name.StartsWith(current, StringComparison.Ordinal))
                |> Option.map (fun name -> candidate name metadata.Help)
                |> Option.toList

            let names = OptionMetadata.names metadata

            matching names
            @ (if metadata.Negatable then
                   names |> List.map OptionMetadata.negation |> matching
               else
                   [])
        )

    fromOptions @ builtIns |> startingWith current |> noFiles

let private helpCandidate = candidate "--help" "Show help"

let private completeArgs
    (builtIns: CompletionCandidate list)
    (globalItems: Item list)
    (items: Item list)
    (stopAtFirstPositional: bool)
    (tokens: string list)
    (current: string)
    : CompletionResult
    =
    let allItems = globalItems @ items
    let options = Item.options allItems
    let arguments = Item.arguments items
    let context = context options stopAtFirstPositional tokens

    let used =
        arguments
        |> List.truncate context.Operands
        |> List.fold (fun (used: Set<string>) argument -> used.Add argument.Name) context.Used

    let availableItems = available used allItems
    let canBeOption = not context.OnlyOperands

    let offerOptions () =
        optionCandidates (Item.options availableItems) used builtIns current

    // --port=80
    let inlineOption =
        match current.IndexOf '=' with
        | index when index > 2 && current.StartsWith("--", StringComparison.Ordinal) && canBeOption ->
            let name = current.Substring(0, index)

            options
            |> List.tryFind (fun metadata ->
                OptionMetadata.hasName name metadata && metadata.Placeholder.IsSome
            )
            |> Option.map (fun metadata -> metadata, current.Substring(index + 1))
        | _ -> None

    match context.RestOption with
    | Some metadata -> restValues metadata current
    | None ->

        match context.Option, inlineOption with
        | Some metadata, _ -> optionValues metadata current
        | None, Some(metadata, prefix) ->
            let result = optionValues metadata prefix
            // The shell replaces the full word, so each candidate includes "--port=".
            let option = current.Substring(0, current.Length - prefix.Length)

            { result with
                Candidates =
                    result.Candidates
                    |> List.map (fun candidate ->
                        { candidate with
                            Label = option + candidate.Label
                        }
                    )
                PathPrefix =
                    match result.Directive with
                    | CompletionDirective.Files
                    | CompletionDirective.Directories -> option + result.PathPrefix
                    | _ -> result.PathPrefix
            }
        | None, None when current.StartsWith("-", StringComparison.Ordinal) && canBeOption ->
            offerOptions ()
        | None, None ->
            let rec pick (index: int) (arguments: ArgumentMetadata list) =
                match arguments with
                | [] -> None
                | argument :: _ when argument.Repeatable || index = 0 -> Some argument
                | _ :: rest -> pick (index - 1) rest

            let isAvailable (argument: ArgumentMetadata) =
                Item.arguments availableItems
                |> List.exists (fun other -> other.Name = argument.Name)

            match pick context.Operands arguments |> Option.filter isAvailable with
            | Some argument ->
                values
                    argument.Choices
                    argument.Complete
                    argument.Hint
                    argument.PathCompletion
                    current
            | None ->
                match Item.rest items with
                | Some _ ->
                    {
                        Candidates = []
                        Directive = CompletionDirective.Default
                        PathPrefix = ""
                    }
                | None when current = "" && canBeOption -> offerOptions ()
                | None -> noFiles []

// The protocol gives one candidate on each line, with a tab before its description.
let private printable (result: CompletionResult) : CompletionResult =
    { result with
        Candidates =
            result.Candidates
            |> List.filter (fun candidate -> not (String.exists Char.IsControl candidate.Label))
            |> List.map (fun candidate ->
                { candidate with
                    Description =
                        candidate.Description
                        |> String.map (fun character ->
                            if Char.IsControl character then
                                ' '
                            else
                                character
                        )
                }
            )
    }

let private candidates (cli: Cli<'Globals, 'Command>) (words: string list) : CompletionResult =
    let previous, current =
        match List.rev words with
        | [] -> [], ""
        | last :: before -> List.rev before, last

    let globalItems = cli.Globals.Items
    let globalOptions = Item.options globalItems

    let resolution =
        Resolve.resolve
            globalOptions
            cli.Version.IsSome
            cli.HelpCommand
            false
            cli.Root
            (Resolve.tokens previous)

    let pending = resolution.Pending |> List.map _.Text
    let rest = resolution.Rest |> List.map _.Text
    let isRoot = List.isEmpty resolution.Path

    let builtIns =
        BuiltIn.options cli.Version.IsSome resolution.NamesCommand
        |> List.map (
            function
            | BuiltInOption.Help -> helpCandidate
            | BuiltInOption.Version -> candidate "--version" "Show the version"
        )

    let completionCandidate = candidate "completion" "Print the shell completion script"

    let builtInCommands =
        if isRoot then
            BuiltIn.rootCommands cli.HelpCommand
            |> List.map (
                function
                | BuiltInCommand.Help -> candidate "help" "Show the help of a command"
                | BuiltInCommand.Completion -> completionCandidate
            )
        else
            []

    let visibleCommands (commands: Command<'Command> list) =
        commands
        |> List.filter (fun command -> not command.Hidden)
        |> List.map (fun command -> candidate command.Name command.Description)

    match resolution.Target with
    | Target.HelpCommand ->
        match Resolve.helpTopic [] cli.Root resolution.Rest with
        | path, Node.Group commands, [] ->
            [
                yield! visibleCommands commands
                if path.IsEmpty then
                    completionCandidate
            ]
            |> startingWith current
            |> noFiles
        | _ -> noFiles []
    | Target.CompletionCommand ->
        completeArgs [ helpCandidate ] [] CompletionCommand.args.Items false rest current
    | Target.Leaf(command, args) ->
        let stopAtFirstPositional = command |> Option.exists _.StopAtFirstPositional

        completeArgs builtIns globalItems args.Items stopAtFirstPositional (pending @ rest) current
    | Target.Group(commands, GroupStop.End) ->
        let defaultItems, stopAtFirstPositional =
            match Resolve.defaultLeaf commands with
            | Some(command, args) -> args.Items, command.StopAtFirstPositional
            | None -> [], false

        let completeDefault () =
            completeArgs builtIns globalItems defaultItems stopAtFirstPositional pending current

        match context globalOptions false pending with
        | {
              Option = Some _
          }
        | {
              RestOption = Some _
          } -> completeDefault ()
        | _ when current.StartsWith("-", StringComparison.Ordinal) -> completeDefault ()
        | _ ->
            let commandCandidates =
                [
                    yield! visibleCommands commands
                    yield! builtInCommands
                ]
                |> startingWith current

            if (Item.arguments defaultItems).IsEmpty && (Item.rest defaultItems).IsNone then
                noFiles commandCandidates
            else
                let result = completeDefault ()

                { result with
                    Candidates = commandCandidates @ result.Candidates
                }
    | Target.Group _
    | Target.Version -> noFiles []

let complete (cli: Cli<'Globals, 'Command>) (words: string list) : CompletionResult =
    candidates cli words |> printable
