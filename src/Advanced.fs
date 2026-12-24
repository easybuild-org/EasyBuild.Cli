namespace EasyBuild.Cli.Advanced

open EasyBuild.Cli

/// One raw value and its source.
type internal Token =
    {
        /// The raw text.
        Text: string
        /// Where the text comes from.
        Source: Source
        /// Where the option that takes the text comes from. For <c>--port 80</c>, it is the token <c>--port</c>.
        OptionSource: Source
    }

/// The definition of an option or a flag that help, completion and verification read.
[<NoComparison; NoEquality>]
type internal OptionMetadata =
    {
        /// The long name, for example <c>--port</c>.
        Long: string
        /// The other long names.
        Aliases: string list
        /// The short name, for example <c>p</c> for <c>-p</c>.
        Short: char option
        /// The description in help.
        Help: string
        /// The name of the value in help. A flag has none.
        Placeholder: string option
        /// The raw value when the option is written without one. See <c>CliOption.withImplicitValue</c>.
        ImplicitValue: string option
        /// The accepted values.
        Choices: string list
        /// The kind of path that completion offers.
        Hint: ValueHint
        /// Gives the path to complete in the typed text.
        PathCompletion: (string -> PathCompletion) option
        /// Gives completion candidates for the value.
        Complete: (string -> CompletionCandidate list) option
        /// True when the option must have a value.
        Required: bool
        /// True when the option can occur more than once.
        Repeatable: bool
        /// The name in help of the tokens that a rest option takes. See <c>CliOption.rest</c> and <c>Flag.rest</c>.
        RestName: string option
        /// True when the flag also accepts <c>--no-</c> before its name.
        Negatable: bool
        /// The environment variable that gives a value when the command line does not.
        EnvironmentVariable: string option
        /// The configuration key that gives a value when the command line and the environment do not.
        ConfigurationKey: string option
        /// The default value, as help shows it.
        DefaultText: string option
        /// The state of a flag when the command line does not give it. See <c>Flag.defaultTo</c>.
        DefaultState: bool option
        /// The note of the value. See <c>Value.withNote</c>.
        ValueNote: string option
        /// The mistakes in the definition of the value. See <c>Value.between</c>.
        ValueMistakes: string list
        /// True when help and completion do not show the option.
        Hidden: bool
        /// The message that the CLI shows when the user passes the option.
        Deprecated: string option
    }

module internal OptionMetadata =

    let hasShort (short: char) (metadata: OptionMetadata) = metadata.Short = Some short

    let tryFindShort (short: char) (options: OptionMetadata list) =
        options |> List.tryFind (hasShort short)

    let names (metadata: OptionMetadata) = metadata.Long :: metadata.Aliases

    let hasName (name: string) (metadata: OptionMetadata) = names metadata |> List.contains name

    let withoutDashes (name: string) =
        if name.StartsWith("--", System.StringComparison.Ordinal) then
            name.Substring 2
        else
            name

    let negation (name: string) = "--no-" + withoutDashes name

/// The definition of a positional argument that help, completion and verification read.
[<NoComparison; NoEquality>]
type internal ArgumentMetadata =
    {
        /// The name in help, for example <c>&lt;PROJECT&gt;</c>.
        Name: string
        /// The description in help.
        Help: string
        /// The accepted values.
        Choices: string list
        /// The kind of path that completion offers.
        Hint: ValueHint
        /// Gives the path to complete in the typed text.
        PathCompletion: (string -> PathCompletion) option
        /// Gives completion candidates for the value.
        Complete: (string -> CompletionCandidate list) option
        /// True when the argument must have a value.
        Required: bool
        /// True when the argument takes all the remaining positional values.
        Repeatable: bool
        /// The default value, as help shows it.
        DefaultText: string option
        /// The note of the value. See <c>Value.withNote</c>.
        ValueNote: string option
        /// The mistakes in the definition of the value. See <c>Value.between</c>.
        ValueMistakes: string list
    }

/// One node of the definition of an <c>Args&lt;'T&gt;</c>.
[<RequireQualifiedAccess; NoComparison; NoEquality>]
type internal Item =
    /// An option or a flag.
    | Option of OptionMetadata
    /// A positional argument.
    | Argument of ArgumentMetadata
    /// The remaining arguments. See <c>Args.rest</c>.
    | Rest of name: string
    /// Alternatives. See <c>Args.oneOf</c>.
    | Exclusive of alternatives: Item list list
    /// A group that is all present or all absent. See <c>Args.optional</c>.
    | AllOrNone of items: Item list
    /// A group with its own section in help. See <c>Args.withHeading</c>.
    | Section of heading: string * items: Item list

/// The raw values of a command line, by option name or argument name.
type internal ParsedValues = System.Collections.Generic.IReadOnlyDictionary<string, Token list>

/// Functions to read the items of an <c>Args&lt;'T&gt;</c>.
[<RequireQualifiedAccess>]
module internal Item =

    /// <summary>
    /// Gives the options and arguments without the groups that contain them.
    /// </summary>
    /// <param name="items">The items.</param>
    let rec flatten (items: Item list) : Item list =
        items
        |> List.collect (
            function
            | Item.Exclusive alternatives -> alternatives |> List.collect flatten
            | Item.AllOrNone children -> flatten children
            | Item.Section(_, children) -> flatten children
            | item -> [ item ]
        )

    /// <summary>
    /// Gives the name of an option or an argument. A group has no name.
    /// </summary>
    /// <param name="item">The item.</param>
    let key (item: Item) : string option =
        match item with
        | Item.Option metadata -> Some metadata.Long
        | Item.Argument metadata -> Some metadata.Name
        | Item.Rest name -> Some name
        | Item.Exclusive _
        | Item.AllOrNone _
        | Item.Section _ -> None

    /// <summary>
    /// Gives all the options and flags.
    /// </summary>
    /// <param name="items">The items.</param>
    let options (items: Item list) : OptionMetadata list =
        flatten items
        |> List.choose (
            function
            | Item.Option metadata -> Some metadata
            | _ -> None
        )

    /// <summary>
    /// Gives all the positional arguments.
    /// </summary>
    /// <param name="items">The items.</param>
    let arguments (items: Item list) : ArgumentMetadata list =
        flatten items
        |> List.choose (
            function
            | Item.Argument metadata -> Some metadata
            | _ -> None
        )

    /// <summary>
    /// Gives the name of the <c>Args.rest</c> item, if there is one.
    /// </summary>
    /// <param name="items">The items.</param>
    let rest (items: Item list) : string option =
        flatten items
        |> List.tryPick (
            function
            | Item.Rest name -> Some name
            | _ -> None
        )
