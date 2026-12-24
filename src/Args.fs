namespace EasyBuild.Cli

open EasyBuild.Cli.Advanced

/// The definition of a set of options and arguments that gives a value of type <c>'T</c>.
///
/// Help, completion and verification read the items without parsing.
[<NoComparison; NoEquality>]
type Args<'T> =
    internal
        {
            /// The options and arguments, as a tree.
            Items: Item list
            /// Converts the raw values to the result, or gives all the errors.
            Run: ParsedValues -> Result<'T, CliError list>
        }

module internal Parsing =

    let tokensOf (key: string) (values: ParsedValues) : Token list =
        match values.TryGetValue key with
        | true, tokens -> tokens
        | false, _ -> []

    // Not Source.IsCommandLine: Fable precompile cannot compile it.
    let isFromCommandLine (token: Token) : bool =
        match token.Source with
        | Source.CommandLine _ -> true
        | Source.EnvironmentVariable _
        | Source.Configuration _ -> false

    let parseToken (value: Value<'T>) (key: string) (token: Token) : Result<'T, CliError list> =
        let parsed =
            try
                value.Parse token.Text
            with error ->
                Error $"'{token.Text}' is not valid: {error.Message}"

        parsed
        |> Result.mapError (fun reason ->
            [ CliError.create (CliErrorKind.InvalidValue(key, reason)) (Some token.Source) ]
        )

    /// Gives the errors of all the tokens, not only the first.
    let parseAll
        (value: Value<'T>)
        (key: string)
        (tokens: Token list)
        : Result<'T list, CliError list>
        =
        let results = tokens |> List.map (parseToken value key)

        let errors =
            results
            |> List.collect (
                function
                | Error errors -> errors
                | Ok _ -> []
            )

        match errors with
        | [] -> results |> List.choose Result.toOption |> Ok
        | errors -> Error errors

    let parseSingle
        (value: Value<'T>)
        (key: string)
        (values: ParsedValues)
        (whenMissing: unit -> Result<'T, CliError list>)
        : Result<'T, CliError list>
        =
        match tokensOf key values with
        | [] -> whenMissing ()
        | [ token ] -> parseToken value key token
        | _ :: second :: _ ->
            Error [ CliError.create (CliErrorKind.RepeatedOption key) (Some second.OptionSource) ]

    let isOff (text: string) : bool =
        match text.ToLowerInvariant() with
        | "false"
        | "0"
        | "no"
        | "off"
        | "" -> true
        | _ -> false

    /// The tokens that select a group, with the name of their option or argument. A flag that the environment or the configuration turns off does not.
    let selectingKeys (items: Item list) (values: ParsedValues) : (string * Token) list =
        Item.flatten items
        |> List.collect (fun item ->
            let tokens =
                match Item.key item with
                | Some key -> tokensOf key values |> List.map (fun token -> key, token)
                | None -> []

            match item with
            | Item.Option metadata when metadata.Placeholder.IsNone ->
                tokens
                |> List.filter (fun (_, token) ->
                    isFromCommandLine token || not (isOff token.Text)
                )
            | _ -> tokens
        )

    let rec describe (items: Item list) : string =
        let join (separator: string) (names: string list) =
            System.String.Join(separator, names |> List.filter (fun name -> name <> ""))

        items
        |> List.map (
            function
            | Item.Exclusive alternatives -> alternatives |> List.map describe |> join " or "
            | Item.AllOrNone children
            | Item.Section(_, children) -> describe children
            | item -> Item.key item |> Option.defaultValue ""
        )
        |> join " + "

    let rec private withoutHidden (items: Item list) : Item list =
        items
        |> List.choose (
            function
            | Item.Option metadata when metadata.Hidden -> None
            | Item.Exclusive alternatives ->
                Some(Item.Exclusive(alternatives |> List.map withoutHidden))
            | Item.AllOrNone children -> Some(Item.AllOrNone(withoutHidden children))
            | Item.Section(heading, children) -> Some(Item.Section(heading, withoutHidden children))
            | item -> Some item
        )

    let rec private requiredOnly (items: Item list) : Item list =
        items
        |> List.choose (
            function
            | Item.Option metadata when not metadata.Required -> None
            | Item.Argument metadata when not metadata.Required -> None
            | Item.AllOrNone _
            | Item.Rest _ -> None
            | Item.Section(heading, children) -> Some(Item.Section(heading, requiredOnly children))
            | item -> Some item
        )

    /// The names in <c>MissingAlternative</c>: the required options and arguments of each alternative, or all of them when it has none.
    /// Without the hidden options, unless all the alternatives are hidden.
    let alternativeNames (alternatives: Item list list) : string list =
        let names (alternatives: Item list list) =
            alternatives |> List.map describe |> List.filter (fun name -> name <> "")

        let alternatives =
            alternatives
            |> List.map (fun alternative ->
                match requiredOnly alternative with
                | required when describe required <> "" -> required
                | _ -> alternative
            )

        match alternatives |> List.map withoutHidden |> names with
        | [] -> names alternatives
        | visible -> visible

    /// The alternatives of each <c>Args.oneOf</c>.
    let rec exclusiveGroups (items: Item list) : Item list list list =
        items
        |> List.collect (
            function
            | Item.Exclusive alternatives ->
                alternatives :: (alternatives |> List.collect exclusiveGroups)
            | Item.AllOrNone children
            | Item.Section(_, children) -> exclusiveGroups children
            | Item.Option _
            | Item.Argument _
            | Item.Rest _ -> []
        )

open Parsing

/// Functions to create and combine definitions of options and arguments.
[<RequireQualifiedAccess>]
module Args =

    /// <summary>
    /// Gives <c>value</c> and reads no option or argument. Use it to start a pipeline of <c>Args.append</c>.
    /// </summary>
    /// <param name="value">The result.</param>
    let succeed (value: 'T) : Args<'T> =
        {
            Items = []
            Run = fun _ -> Ok value
        }

    /// <summary>
    /// Transforms the result.
    /// </summary>
    /// <param name="mapping">The function that transforms the result.</param>
    /// <param name="args">The options and arguments.</param>
    let map (mapping: 'T -> 'U) (args: Args<'T>) : Args<'U> =
        {
            Items = args.Items
            Run = args.Run >> Result.map mapping
        }

    /// <summary>
    /// Combines two definitions. When both fail, the result contains the errors of both.
    /// </summary>
    /// <param name="mapping">The function that combines the two results.</param>
    /// <param name="first">The first definition.</param>
    /// <param name="second">The second definition.</param>
    let map2 (mapping: 'A -> 'B -> 'C) (first: Args<'A>) (second: Args<'B>) : Args<'C> =
        {
            Items = first.Items @ second.Items
            Run =
                fun values ->
                    match first.Run values, second.Run values with
                    | Ok firstValue, Ok secondValue -> Ok(mapping firstValue secondValue)
                    | Error firstErrors, Error secondErrors -> Error(firstErrors @ secondErrors)
                    | Error errors, Ok _
                    | Ok _, Error errors -> Error errors
        }

    /// <summary>
    /// Applies the function in <c>accumulated</c> to the value of <c>next</c>.
    ///
    /// The function receives the values in the order of the <c>append</c> calls.
    /// </summary>
    /// <param name="next">The definition of the next value.</param>
    /// <param name="accumulated">The definition that gives the function.</param>
    let append (next: Args<'A>) (accumulated: Args<'A -> 'B>) : Args<'B> =
        map2 (fun mapping value -> mapping value) accumulated next

    /// <summary>
    /// Transforms the complete result with a function that can fail. An <c>Error</c> contains the message that the user sees.
    ///
    /// The parser reports the error with the other usage errors.
    /// </summary>
    /// <param name="mapping">The function that transforms the result, or gives <c>Error message</c> for a wrong one.</param>
    /// <param name="args">The options and arguments.</param>
    let tryMap (mapping: 'T -> Result<'U, string>) (args: Args<'T>) : Args<'U> =
        {
            Items = args.Items
            Run =
                fun values ->
                    args.Run values
                    |> Result.bind (fun value ->
                        mapping value
                        |> Result.mapError (fun message ->
                            [ CliError.create (CliErrorKind.Validation message) None ]
                        )
                    )
        }

    /// <summary>
    /// Adds a check on the complete result. An <c>Error</c> contains the message that the user sees.
    ///
    /// The parser reports the error with the other usage errors.
    /// </summary>
    /// <param name="check">The function that gives <c>Error message</c> for a wrong result.</param>
    /// <param name="args">The options and arguments.</param>
    let validate (check: 'T -> Result<'T, string>) (args: Args<'T>) : Args<'T> = tryMap check args

    /// <summary>
    /// Accepts exactly one of the alternatives.
    ///
    /// The alternative is the one with options or arguments on the command line.
    /// When there is none, it is the one with a value from an environment variable or the configuration. Defaults do not select an alternative.
    /// </summary>
    /// <param name="alternatives">The alternatives. Each one gives the same type.</param>
    let oneOf (alternatives: Args<'T> list) : Args<'T> =
        {
            Items = [ Item.Exclusive(alternatives |> List.map _.Items) ]
            Run =
                fun values ->
                    let selecting (accept: Token -> bool) =
                        alternatives
                        |> List.choose (fun alternative ->
                            selectingKeys alternative.Items values
                            |> List.tryFind (snd >> accept)
                            |> Option.map (fun (key, token) -> alternative, key, token)
                        )

                    let used =
                        match selecting isFromCommandLine with
                        | [] -> selecting (fun _ -> true)
                        | used -> used

                    match used with
                    | [ chosen, _, _ ] -> chosen.Run values
                    | [] ->
                        let names = alternatives |> List.map _.Items |> alternativeNames

                        Error [ CliError.create (CliErrorKind.MissingAlternative names) None ]
                    | (_, firstKey, _) :: (_, secondKey, token) :: _ ->
                        Error
                            [
                                CliError.create
                                    (CliErrorKind.ConflictingAlternatives(firstKey, secondKey))
                                    (Some token.OptionSource)
                            ]
        }

    /// <summary>
    /// Accepts all the group or none of it.
    ///
    /// The result is <c>None</c> when no option or argument of the group has a value. Defaults do not count.
    /// </summary>
    /// <param name="group">The group of options and arguments.</param>
    let optional (group: Args<'T>) : Args<'T option> =
        {
            Items = [ Item.AllOrNone group.Items ]
            Run =
                fun values ->
                    if (selectingKeys group.Items values).IsEmpty then
                        Ok None
                    else
                        group.Run values |> Result.map Some
        }

    /// <summary>
    /// Shows the options of the group in a help section with this heading.
    /// </summary>
    /// <param name="heading">The heading of the section.</param>
    /// <param name="args">The options and arguments.</param>
    let withHeading (heading: string) (args: Args<'T>) : Args<'T> =
        {
            Items = [ Item.Section(heading, args.Items) ]
            Run = args.Run
        }

    /// <summary>
    /// Collects the positional values that no argument takes. The tokens after <c>--</c> are positional values.
    /// </summary>
    /// <param name="name">The name in help, for example <c>&lt;ARGS&gt;</c>.</param>
    let rest (name: string) : Args<string list> =
        {
            Items = [ Item.Rest name ]
            Run = fun values -> Ok(tokensOf name values |> List.map _.Text)
        }
