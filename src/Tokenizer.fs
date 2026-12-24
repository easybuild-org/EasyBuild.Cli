/// Parsing step 2 of 3: <c>Resolve</c> finds the command, <c>Tokenizer</c> sorts the raw tokens by option and argument, <c>Args.Run</c> converts them.
module internal EasyBuild.Cli.Tokenizer

open System
open System.Collections.Generic
open EasyBuild.Cli.Advanced

let isOption (text: string) =
    text.StartsWith("-", StringComparison.Ordinal) && text.Length > 1

type Tokenized =
    {
        /// The keys are the main names: <c>Args.Run</c> never sees an alias or a short name.
        Values: ParsedValues
        Errors: CliError list
        /// The main names of the options that have an error, and of the options that an unknown option suggests.
        Blamed: string list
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

    let values = Dictionary<string, ResizeArray<Token>>()
    let errors = ResizeArray<CliError>()
    let blamed = ResizeArray<string>()
    let operands = ResizeArray<Token>()
    let mutable uncertain: Token option = None

    let add (key: string) (token: Token) =
        match values.TryGetValue key with
        | true, existing -> existing.Add token
        | false, _ -> values.[key] <- ResizeArray [ token ]

    let fail (kind: CliErrorKind) (token: Token) =
        errors.Add(CliError.create kind (Some token.Source))

    let blame (name: string) =
        match options |> List.tryFind (OptionMetadata.hasName name) with
        | Some metadata -> blamed.Add metadata.Long
        | None -> ()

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

    let suggestion (name: string) =
        let candidates =
            [
                for metadata in options do
                    if not metadata.Hidden then
                        yield! OptionMetadata.names metadata

                        if metadata.Negatable then
                            yield! OptionMetadata.names metadata |> List.map OptionMetadata.negation
                yield! builtInOptions
            ]

        Suggest.closest candidates name

    let shortHelp = "-" + string BuiltIn.shortHelp

    let rec loop (tokens: Token list) =
        match Shape.step options Shape.anyValue tokens with
        | None -> ()
        // -- a --b: all the tokens after -- are positional values
        | Some {
                   Shape = Shape.DoubleDash
                   Rest = rest
               } -> operands.AddRange rest
        | Some({
                   Token = token
                   Shape = Shape.Option option
               } as step) ->
            let isLong = token.Text.StartsWith("--", StringComparison.Ordinal)
            let name = token.Text.Split('=').[0]

            match option.Known with
            // --verbose=x, where --verbose is a flag, or --help=x
            | [ metadata ] when isLong && option.Inline.IsSome && metadata.Placeholder.IsNone ->
                fail (CliErrorKind.UnexpectedValue name) token
                blame name
                loop step.Rest
            | [] when isLong && option.Inline.IsSome && name = BuiltIn.optionName BuiltInOption.Help ->
                fail (CliErrorKind.UnexpectedValue name) token
                loop step.Rest
            | known ->
                // h in -hx, the built-in help next to an unknown short option
                let unknown =
                    match option.Unknown |> List.filter ((<>) shortHelp) with
                    | [] -> option.Unknown
                    | others -> others

                for unknownName in unknown do
                    let suggested =
                        if isLong then
                            suggestion unknownName
                        else
                            None

                    fail (CliErrorKind.UnknownOption(unknownName, suggested)) token
                    suggested |> Option.iter blame

                match List.tryLast unknown with
                | Some last when
                    option.Inline.IsNone
                    && token.Text.EndsWith(last.Substring 1, StringComparison.Ordinal)
                    ->
                    markUncertain step.Rest
                | _ -> ()

                for metadata in known do
                    match metadata.Placeholder, option.Inline, step.Value with
                    | None, _, _ ->
                        add
                            metadata.Long
                            { token with
                                Text =
                                    if isLong && not (OptionMetadata.hasName name metadata) then
                                        "false"
                                    else
                                        "true"
                            }
                    | Some _, Some text, _ ->
                        add
                            metadata.Long
                            { token with
                                Text = text
                            }
                    | Some _, None, _ when metadata.ImplicitValue.IsSome ->
                        add
                            metadata.Long
                            { token with
                                Text = metadata.ImplicitValue.Value
                            }
                    // --port 80: the next token is the value, even when it starts with -
                    | Some _, None, Some value ->
                        add
                            metadata.Long
                            { value with
                                OptionSource = token.Source
                            }
                    | Some _, None, None ->
                        let written =
                            if isLong then
                                name
                            else
                                "-" + string metadata.Short.Value

                        missingValue written metadata token

                        if isLong then
                            blame name
                        else
                            blamed.Add metadata.Long

                match option.Rest with
                | Some metadata -> loop (takenBy metadata token step.Rest)
                | None -> loop step.Rest
        // A positional value
        | Some {
                   Token = token
                   Rest = rest
               } ->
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
        let fallback
            (name: string option)
            (read: string -> string option)
            (source: string -> Source)
            =
            match name with
            | Some name when not (values.ContainsKey metadata.Long) ->
                match read name with
                | Some text ->
                    add
                        metadata.Long
                        {
                            Text = text
                            Source = source name
                            OptionSource = source name
                        }
                | None -> ()
            | _ -> ()

        // Priority: command line, environment variable, configuration key. Args.Run applies the default.
        fallback metadata.EnvironmentVariable environment Source.EnvironmentVariable
        fallback metadata.ConfigurationKey configuration Source.Configuration

    let parsed = Dictionary<string, Token list>()

    for pair in values do
        parsed.[pair.Key] <- List.ofSeq pair.Value

    {
        Values = parsed
        Errors = List.ofSeq errors
        Blamed = List.ofSeq blamed
        Uncertain =
            match uncertain with
            | None -> []
            | Some value ->
                operands
                |> Seq.skipWhile (fun operand -> operand.Source <> value.Source)
                |> Seq.map _.Source
                |> List.ofSeq
    }
