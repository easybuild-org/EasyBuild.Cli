namespace EasyBuild.Cli

open System
open EasyBuild.Cli.Advanced

/// What a token that starts with <c>-</c> contains.
type internal OptionToken =
    {
        /// The options of the token, in their order: <c>v</c> and <c>p</c> in <c>-vp80</c>.
        Known: OptionMetadata list
        /// The names that are not options, also <c>-h</c>: <c>-x</c> in <c>-xv</c>.
        Unknown: string list
        /// The value in the token: <c>80</c> in <c>--port=80</c> and <c>-vp80</c>.
        Inline: string option
        /// The option that takes the next token as its value: <c>--port</c>, or <c>p</c> in <c>-vp</c>.
        TakesNext: OptionMetadata option
        /// The option that takes all the tokens after this one.
        Rest: OptionMetadata option
    }

[<RequireQualifiedAccess>]
type internal Shape =
    | DoubleDash
    | Positional
    | Option of OptionToken

/// A token, and the next one when it is the value of an option in the token.
type internal Step =
    {
        Token: Token
        Shape: Shape
        Value: Token option
        Rest: Token list
    }

module internal Shape =

    let private takesNextToken (metadata: OptionMetadata) =
        metadata.Placeholder.IsSome && metadata.ImplicitValue.IsNone

    let private long (options: OptionMetadata list) (text: string) : OptionToken =
        let name, inlineValue =
            match text.IndexOf '=' with
            | -1 -> text, None
            | index -> text.Substring(0, index), Some(text.Substring(index + 1))

        let named = options |> List.tryFind (OptionMetadata.hasName name)

        let negated =
            if name.StartsWith("--no-", StringComparison.Ordinal) then
                options
                |> List.tryFind (fun metadata ->
                    metadata.Negatable && OptionMetadata.hasName ("--" + name.Substring 5) metadata
                )
            else
                None

        {
            Known = named |> Option.orElse negated |> Option.toList
            Unknown =
                if named.IsNone && negated.IsNone then
                    [ name ]
                else
                    []
            Inline = inlineValue
            TakesNext =
                named
                |> Option.filter (fun metadata -> inlineValue.IsNone && takesNextToken metadata)
            Rest = named |> Option.filter _.RestName.IsSome
        }

    let private shorts (options: OptionMetadata list) (text: string) : OptionToken =
        let rec walk (index: int) (known: OptionMetadata list) (unknown: string list) =
            let token valueOption =
                {
                    Known = List.rev known @ Option.toList valueOption
                    Unknown = List.rev unknown
                    Inline =
                        if index + 1 < text.Length then
                            Some(text.Substring(index + 1))
                        else
                            None
                    TakesNext =
                        valueOption
                        |> Option.filter (fun metadata ->
                            index = text.Length - 1 && takesNextToken metadata
                        )
                    Rest =
                        valueOption
                        |> Option.filter _.RestName.IsSome
                        |> Option.orElse (known |> List.tryFind _.RestName.IsSome)
                }

            if index >= text.Length then
                token None
            else
                match OptionMetadata.tryFindShort text.[index] options with
                | Some metadata when metadata.Placeholder.IsNone ->
                    walk (index + 1) (metadata :: known) unknown
                | Some metadata -> token (Some metadata)
                | None ->
                    let width =
                        if Char.IsSurrogatePair(text, index) then
                            2
                        else
                            1

                    walk (index + width) known (("-" + text.Substring(index, width)) :: unknown)

        walk 1 [] []

    let classify (options: OptionMetadata list) (text: string) : Shape =
        if text = "--" then
            Shape.DoubleDash
        elif text.StartsWith("--", StringComparison.Ordinal) then
            Shape.Option(long options text)
        elif text.StartsWith("-", StringComparison.Ordinal) && text.Length > 1 then
            Shape.Option(shorts options text)
        else
            Shape.Positional

    /// <c>accepts</c> tells if the option that takes the next token accepts it as its value.
    let step
        (options: OptionMetadata list)
        (accepts: OptionMetadata -> Token -> bool)
        (tokens: Token list)
        : Step option
        =
        match tokens with
        | [] -> None
        | token :: rest ->
            let shape = classify options token.Text

            match shape, rest with
            | Shape.Option {
                               TakesNext = Some metadata
                           },
              value :: afterValue when accepts metadata value ->
                Some
                    {
                        Token = token
                        Shape = shape
                        Value = Some value
                        Rest = afterValue
                    }
            | _ ->
                Some
                    {
                        Token = token
                        Shape = shape
                        Value = None
                        Rest = rest
                    }

    let anyValue (_: OptionMetadata) (_: Token) = true
