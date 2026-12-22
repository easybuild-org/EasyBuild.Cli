/// Parsing step 2 of 3: <c>Resolve</c> finds the command, <c>Tokenizer</c> sorts the raw tokens by option and argument, <c>Args.Run</c> converts them.
module internal EasyBuild.Cli.Tokenizer

open System
open System.Collections.Generic
open EasyBuild.Cli.Advanced

let private takesNextToken (metadata: OptionMetadata) =
    metadata.Placeholder.IsSome && metadata.ImplicitValue.IsNone

/// The option that takes the next token as its value: <c>--port</c>, or <c>p</c> in <c>-vp</c>. <c>--port=80</c> and <c>-p80</c> take no token, nor does an option with an implicit value.
let optionTakingValue (options: OptionMetadata list) (text: string) : OptionMetadata option =
    if text.StartsWith("--", StringComparison.Ordinal) && not (text.Contains "=") then
        options
        |> List.tryFind (fun metadata ->
            OptionMetadata.hasName text metadata && takesNextToken metadata
        )
    elif
        text.StartsWith("-", StringComparison.Ordinal)
        && not (text.StartsWith("--", StringComparison.Ordinal))
        && text.Length >= 2
    then
        let rec walk (index: int) =
            match
                options
                |> List.tryFind (fun metadata -> OptionMetadata.hasShort text.[index] metadata)
            with
            | Some metadata when metadata.Placeholder.IsSome ->
                if index = text.Length - 1 && takesNextToken metadata then
                    Some metadata
                else
                    None
            | Some _ when index < text.Length - 1 -> walk (index + 1)
            | _ -> None

        walk 1
    else
        None

let isOption (text: string) =
    text.StartsWith("-", StringComparison.Ordinal) && text.Length > 1

/// The option in this token that takes all the tokens after it.
let restOption (options: OptionMetadata list) (text: string) : OptionMetadata option =
    if text.StartsWith("--", StringComparison.Ordinal) then
        let name = text.Split('=').[0]

        options
        |> List.tryFind (fun metadata ->
            OptionMetadata.hasName name metadata && metadata.RestName.IsSome
        )
    elif isOption text then
        let rec shorts (index: int) =
            if index >= text.Length then
                None
            else
                match
                    options
                    |> List.tryFind (fun metadata -> OptionMetadata.hasShort text.[index] metadata)
                with
                | Some metadata when metadata.RestName.IsSome -> Some metadata
                | Some metadata when metadata.Placeholder.IsSome -> None
                | _ -> shorts (index + 1)

        shorts 1
    else
        None

/// The first rest option that is not the value of another option.
let rec findRestOption (options: OptionMetadata list) (tokens: string list) =
    match tokens with
    | []
    | "--" :: _ -> None
    | token :: rest ->
        match restOption options token, optionTakingValue options token, rest with
        | Some metadata, _, _ -> Some metadata
        | None, Some _, _ :: afterValue -> findRestOption options afterValue
        | None, _, _ -> findRestOption options rest

/// True for <c>-h</c>, also bundled with known short options: <c>-vh</c>, <c>-hv</c>, <c>-hp80</c>.
let isShortHelp (options: OptionMetadata list) (text: string) : bool =
    let rec shorts (index: int) (seenHelp: bool) =
        if index >= text.Length then
            seenHelp
        elif text.[index] = 'h' then
            shorts (index + 1) true
        else
            match
                options
                |> List.tryFind (fun metadata -> OptionMetadata.hasShort text.[index] metadata)
            with
            | Some metadata when metadata.Placeholder.IsNone -> shorts (index + 1) seenHelp
            | Some _ -> seenHelp
            | None -> false

    isOption text
    && not (text.StartsWith("--", StringComparison.Ordinal))
    && shorts 1 false

/// True when the token contains only these options: <c>--port=80</c>, <c>--no-color</c>, <c>-vp80</c>.
let isOptionOf (options: OptionMetadata list) (text: string) : bool =
    if text.StartsWith("--", StringComparison.Ordinal) then
        let name = text.Split('=').[0]

        options
        |> List.exists (fun metadata ->
            OptionMetadata.hasName name metadata
            || (metadata.Negatable
                && OptionMetadata.names metadata
                   |> List.exists (fun other -> OptionMetadata.negation other = name))
        )
    else
        let rec shorts (index: int) =
            if index >= text.Length then
                true
            else
                match
                    options
                    |> List.tryFind (fun metadata -> OptionMetadata.hasShort text.[index] metadata)
                with
                | Some metadata when metadata.Placeholder.IsSome -> true
                | Some _ -> shorts (index + 1)
                | None -> false

        isOption text && shorts 1

type Tokenized =
    {
        /// The keys are the main names: <c>Args.Run</c> never sees an alias or a short name.
        Values: ParsedValues
        Errors: CliError list
        /// The positional values from the one after an unknown option, which can be its value. Their place is not sure.
        Uncertain: Source list
    }

/// <c>builtInOptions</c> are the options that <c>Cli.parse</c> handles itself, such as <c>--help</c>. They are only suggestions here.
let tokenize
    (environment: string -> string option)
    (configuration: string -> string option)
    (stopAtFirstPositional: bool)
    (builtInOptions: string list)
    (items: Item list)
    (tokens: Token list)
    : Tokenized
    =
    let options = Item.options items
    let arguments = Item.arguments items
    let restName = Item.rest items

    let byLong = Dictionary<string, OptionMetadata>()
    let byShort = Dictionary<char, OptionMetadata>()

    for metadata in options do
        for name in OptionMetadata.names metadata do
            if not (byLong.ContainsKey name) then
                byLong.[name] <- metadata

        match metadata.Short with
        | Some short when not (byShort.ContainsKey short) -> byShort.[short] <- metadata
        | _ -> ()

    let find (table: Dictionary<'Key, OptionMetadata>) (key: 'Key) =
        match table.TryGetValue key with
        | true, metadata -> Some metadata
        | false, _ -> None

    let values = Dictionary<string, ResizeArray<Token>>()
    let errors = ResizeArray<CliError>()
    let operands = ResizeArray<Token>()
    let mutable uncertain: Token option = None

    let add (key: string) (token: Token) =
        match values.TryGetValue key with
        | true, existing -> existing.Add token
        | false, _ -> values.[key] <- ResizeArray [ token ]

    let fail (kind: CliErrorKind) (token: Token) =
        errors.Add(CliError.create kind (Some token.Source))

    let missingValue (name: string) (metadata: OptionMetadata) (token: Token) =
        fail (CliErrorKind.MissingOptionValue(name, metadata.Placeholder.Value)) token

    /// Gives the tokens that the loop must still read.
    let takenBy (metadata: OptionMetadata) (option: Token) (rest: Token list) : Token list =
        if metadata.RestName.IsSome then
            for token in rest do
                add
                    metadata.Long
                    { token with
                        OptionSource = option.Source
                    }

            []
        else
            rest

    let markUncertain (rest: Token list) =
        match rest with
        | next :: _ when uncertain.IsNone && next.Text <> "--" && not (isOption next.Text) ->
            uncertain <- Some next
        | _ -> ()

    let rec loop (tokens: Token list) =
        match tokens with
        | [] -> ()
        // -- a --b: all the tokens after -- are positional values
        | token :: rest when token.Text = "--" -> operands.AddRange rest
        | token :: rest when token.Text.StartsWith("--", StringComparison.Ordinal) ->
            let name, inlineValue =
                match token.Text.IndexOf '=' with
                | -1 -> token.Text, None
                | index -> token.Text.Substring(0, index), Some(token.Text.Substring(index + 1))

            match find byLong name, inlineValue, rest with
            // --verbose=x, where --verbose is a flag
            | Some metadata, Some _, _ when metadata.Placeholder.IsNone ->
                fail (CliErrorKind.UnexpectedValue name) token
                loop rest
            // --verbose
            | Some metadata, _, _ when metadata.Placeholder.IsNone ->
                add
                    metadata.Long
                    { token with
                        Text = "true"
                    }

                loop (takenBy metadata token rest)
            // --pre-release, where --pre-release has an implicit value
            | Some metadata, None, _ when metadata.ImplicitValue.IsSome ->
                add
                    metadata.Long
                    { token with
                        Text = metadata.ImplicitValue.Value
                    }

                loop (takenBy metadata token rest)
            // --port=80
            | Some metadata, Some value, _ ->
                add
                    metadata.Long
                    { token with
                        Text = value
                    }

                loop (takenBy metadata token rest)
            // --port 80: the next token is the value, even when it starts with -
            | Some metadata, None, next :: afterValue ->
                add
                    metadata.Long
                    { next with
                        OptionSource = token.Source
                    }

                loop (takenBy metadata token afterValue)
            // --port, at the end of the command line
            | Some metadata, None, [] -> missingValue name metadata token
            // --no-color, or an unknown option
            | None, _, _ ->
                let negated =
                    if name.StartsWith("--no-", StringComparison.Ordinal) then
                        find byLong ("--" + name.Substring 5) |> Option.filter _.Negatable
                    else
                        None

                match negated, inlineValue with
                | Some _, Some _ -> fail (CliErrorKind.UnexpectedValue name) token
                | None, Some _ when name = "--help" ->
                    fail (CliErrorKind.UnexpectedValue name) token
                | Some metadata, None ->
                    add
                        metadata.Long
                        { token with
                            Text = "false"
                        }
                | None, _ ->
                    let candidates =
                        [
                            for metadata in options do
                                if not metadata.Hidden then
                                    yield! OptionMetadata.names metadata

                                    if metadata.Negatable then
                                        yield!
                                            OptionMetadata.names metadata
                                            |> List.map OptionMetadata.negation
                            yield! builtInOptions
                        ]

                    let suggestion = Suggest.closest candidates name

                    fail (CliErrorKind.UnknownOption(name, suggestion)) token

                    if inlineValue.IsNone then
                        markUncertain rest

                loop rest
        // -v, -p 80, -p80, -vp 80: a lone - is a positional value
        | token :: rest when
            token.Text.StartsWith("-", StringComparison.Ordinal) && token.Text.Length > 1
            ->
            let text = token.Text

            let hasUnknownShort () =
                let rec scan (index: int) =
                    if index >= text.Length then
                        false
                    elif text.[index] = 'h' then
                        scan (index + 1)
                    else
                        match find byShort text.[index] with
                        | Some metadata when metadata.Placeholder.IsNone -> scan (index + 1)
                        | Some _ -> false
                        | None -> true

                scan 1

            // Gives the tokens that the loop must still read. The last rest flag of the token takes them.
            let rec shorts
                (index: int)
                (restFlag: OptionMetadata option)
                (rest: Token list)
                : Token list
                =
                let finish rest =
                    match restFlag with
                    | Some metadata -> takenBy metadata token rest
                    | None -> rest

                if index >= text.Length then
                    finish rest
                else
                    match find byShort text.[index] with
                    // v in -vp
                    | Some metadata when metadata.Placeholder.IsNone ->
                        add
                            metadata.Long
                            { token with
                                Text = "true"
                            }

                        let restFlag =
                            if metadata.RestName.IsSome then
                                Some metadata
                            else
                                restFlag

                        shorts (index + 1) restFlag rest
                    // p in -p80
                    | Some metadata when index + 1 < text.Length ->
                        add
                            metadata.Long
                            { token with
                                Text = text.Substring(index + 1)
                            }

                        rest |> takenBy metadata token |> finish
                    // p in -vp, where -p has an implicit value
                    | Some metadata when metadata.ImplicitValue.IsSome ->
                        add
                            metadata.Long
                            { token with
                                Text = metadata.ImplicitValue.Value
                            }

                        rest |> takenBy metadata token |> finish
                    // p in -vp 80
                    | Some metadata ->
                        match rest with
                        | next :: afterValue ->
                            add
                                metadata.Long
                                { next with
                                    OptionSource = token.Source
                                }

                            afterValue |> takenBy metadata token |> finish
                        | [] ->
                            missingValue ("-" + string text.[index]) metadata token
                            []
                    // h in -hx, the built-in help next to an unknown short option
                    | None when text.[index] = 'h' && hasUnknownShort () ->
                        shorts (index + 1) restFlag rest
                    | None ->
                        let width =
                            if
                                index + 1 < text.Length
                                && int text.[index] >= 0xD800
                                && int text.[index] <= 0xDBFF
                                && int text.[index + 1] >= 0xDC00
                                && int text.[index + 1] <= 0xDFFF
                            then
                                2
                            else
                                1

                        fail
                            (CliErrorKind.UnknownOption("-" + text.Substring(index, width), None))
                            token

                        if index + width = text.Length then
                            markUncertain rest

                        shorts (index + width) restFlag rest

            loop (shorts 1 None rest)
        // A positional value
        | token :: rest ->
            operands.Add token

            if stopAtFirstPositional then
                operands.AddRange rest
            else
                loop rest

    loop tokens

    let rec extras (definitions: ArgumentMetadata list) (remaining: Token list) =
        match definitions, remaining with
        | _, [] -> []
        | [], extra -> extra
        | definition :: _, _ when definition.Repeatable -> []
        | _ :: otherDefinitions, _ :: rest -> extras otherDefinitions rest

    // An extra value is an error only if it is also one when the unknown option takes the uncertain value.
    let isSurelyExtra (token: Token) =
        match uncertain with
        | None -> true
        | Some value ->
            operands
            |> Seq.filter (fun operand -> operand.Source <> value.Source)
            |> List.ofSeq
            |> extras arguments
            |> List.exists (fun extra -> extra.Source = token.Source)

    // Gives the positional values to the arguments, in the order of the definition.
    let rec assign (definitions: ArgumentMetadata list) (remaining: Token list) =
        match definitions, remaining with
        | _, [] -> ()
        // More values than arguments: Args.rest takes them, or they are errors.
        | [], extra ->
            match restName with
            | Some name ->
                for token in extra do
                    add name token
            | None ->
                for token in extra do
                    if isSurelyExtra token then
                        fail (CliErrorKind.UnexpectedArgument token.Text) token
        // A repeatable argument takes all the values that remain, so no later argument gets one.
        | definition :: _, all when definition.Repeatable ->
            for token in all do
                add definition.Name token
        // One value for one argument
        | definition :: otherDefinitions, token :: rest ->
            add definition.Name token
            assign otherDefinitions rest

    assign arguments (List.ofSeq operands)

    for metadata in options do
        // Priority: command line, environment variable, configuration key. Args.Run applies the default.
        match metadata.EnvironmentVariable with
        | Some name when not (values.ContainsKey metadata.Long) ->
            match environment name with
            | Some text ->
                add
                    metadata.Long
                    {
                        Text = text
                        Source = Source.EnvironmentVariable name
                        OptionSource = Source.EnvironmentVariable name
                    }
            | None -> ()
        | _ -> ()

        match metadata.ConfigurationKey with
        | Some key when not (values.ContainsKey metadata.Long) ->
            match configuration key with
            | Some text ->
                add
                    metadata.Long
                    {
                        Text = text
                        Source = Source.Configuration key
                        OptionSource = Source.Configuration key
                    }
            | None -> ()
        | _ -> ()

    let parsed = Dictionary<string, Token list>()

    for pair in values do
        parsed.[pair.Key] <- List.ofSeq pair.Value

    {
        Values = parsed
        Errors = List.ofSeq errors
        Uncertain =
            match uncertain with
            | None -> []
            | Some value ->
                operands
                |> Seq.skipWhile (fun operand -> operand.Source <> value.Source)
                |> Seq.map _.Source
                |> List.ofSeq
    }
