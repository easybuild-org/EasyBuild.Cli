namespace EasyBuild.Cli

/// Where a raw value comes from.
[<RequireQualifiedAccess>]
type Source =
    /// The token at this index in the arguments, from 0.
    | CommandLine of index: int
    /// The environment variable with this name.
    | EnvironmentVariable of name: string
    /// The configuration key with this name. See <c>Cli.withConfiguration</c>.
    | Configuration of key: string

/// One raw value and its source.
type Token =
    {
        /// The raw text.
        Text: string
        /// Where the text comes from.
        Source: Source
        /// Where the option that takes the text comes from. For <c>--port 80</c>, it is the token <c>--port</c>.
        OptionSource: Source
    }

/// The kinds of usage errors.
[<RequireQualifiedAccess>]
type CliErrorKind =
    /// An option that the command does not define, with the closest known name.
    | UnknownOption of name: string * suggestion: string option
    /// A command that the group does not define, with the closest known name.
    | UnknownCommand of name: string * suggestion: string option
    /// An option without its value at the end of the command line.
    | MissingOptionValue of name: string * placeholder: string
    /// A value that the parse function of the option or argument rejects.
    | InvalidValue of name: string * reason: string
    /// A required option that has no value, with its environment variable if it has one.
    | MissingRequiredOption of
        name: string *
        placeholder: string *
        environmentVariable: string option
    /// A required positional argument that has no value.
    | MissingRequiredArgument of name: string
    /// An option that accepts one value, given more than once.
    | RepeatedOption of name: string
    /// A positional argument that the command does not accept.
    | UnexpectedArgument of text: string
    /// A value for a flag, for example <c>--verbose=false</c>.
    | UnexpectedValue of name: string
    /// A group called with <c>--</c> and without a command.
    | MissingCommand
    /// None of the alternatives of <c>Args.oneOf</c> is on the command line.
    | MissingAlternative of alternatives: string list
    /// Two alternatives of <c>Args.oneOf</c> are on the command line.
    | ConflictingAlternatives of first: string * second: string
    /// A message from <c>Args.validate</c>.
    | Validation of message: string

/// A usage error.
type CliError =
    {
        /// What is wrong.
        Kind: CliErrorKind
        /// Where the wrong value comes from, when it is known.
        Source: Source option
    }

/// The definition of an option or a flag that help, completion and verification read.
[<NoComparison; NoEquality>]
type OptionMetadata =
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
        Complete: (string -> string list) option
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
        DefaultState: bool option
        /// The note of the value. See <c>Value.withNote</c>.
        ValueNote: string option
        /// The mistakes in the definition of the value. See <c>Value.between</c>.
        ValueMistakes: string list
    }

module internal OptionMetadata =

    let hasShort (short: char) (metadata: OptionMetadata) =
        match metadata.Short with
        | Some value -> value = short
        | None -> false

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
type ArgumentMetadata =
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
        Complete: (string -> string list) option
        /// True when the argument must have a value.
        Required: bool
        /// True when the argument takes all the remaining positional values.
        Repeatable: bool
        /// The note of the value. See <c>Value.withNote</c>.
        ValueNote: string option
        /// The mistakes in the definition of the value. See <c>Value.between</c>.
        ValueMistakes: string list
    }

/// One node of the definition of an <c>Args&lt;'T&gt;</c>.
[<RequireQualifiedAccess; NoComparison; NoEquality>]
type Item =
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
type ParsedValues = System.Collections.Generic.IReadOnlyDictionary<string, Token list>

/// The definition of a set of options and arguments that gives a value of type <c>'T</c>.
///
/// Help, completion and verification read the items without parsing.
[<NoComparison; NoEquality>]
type Args<'T> =
    {
        /// The options and arguments, as a tree.
        Items: Item list
        /// Converts the raw values to the result, or gives all the errors.
        Run: ParsedValues -> Result<'T, CliError list>
    }

module internal Description =

    let normalize (text: string) : string = text.Replace("\r\n", "\n")

    let firstParagraph (text: string) : string =
        let text = normalize text

        match text.IndexOf("\n\n", System.StringComparison.Ordinal) with
        | -1 -> text
        | index -> text.Substring(0, index)

/// Functions for usage errors.
[<RequireQualifiedAccess>]
module CliError =

    /// <summary>
    /// Creates a usage error.
    /// </summary>
    /// <param name="kind">What is wrong.</param>
    /// <param name="source">Where the wrong value comes from.</param>
    let create (kind: CliErrorKind) (source: Source option) : CliError =
        {
            Kind = kind
            Source = source
        }

    let private describe (error: CliError) : string =
        match error.Kind with
        | CliErrorKind.UnknownOption(name, suggestion) ->
            match suggestion with
            | Some suggestion -> $"unknown option '{name}', did you mean '{suggestion}'?"
            | None -> $"unknown option '{name}'"
        | CliErrorKind.UnknownCommand(name, suggestion) ->
            match suggestion with
            | Some suggestion -> $"unknown command '{name}', did you mean '{suggestion}'?"
            | None -> $"unknown command '{name}'"
        | CliErrorKind.MissingOptionValue(name, placeholder) ->
            $"option {name} needs a value {placeholder}"
        | CliErrorKind.InvalidValue(name, reason) -> $"{name}: {reason}"
        | CliErrorKind.MissingRequiredOption(name, placeholder, None) ->
            $"missing required option {name} {placeholder}"
        | CliErrorKind.MissingRequiredOption(name, placeholder, Some variable) ->
            $"missing required option {name} {placeholder} (or set {variable})"
        | CliErrorKind.MissingRequiredArgument name -> $"missing required argument {name}"
        | CliErrorKind.RepeatedOption name -> $"{name} can only be given once"
        | CliErrorKind.UnexpectedArgument text -> $"unexpected argument '{text}'"
        | CliErrorKind.UnexpectedValue name -> $"option {name} does not take a value"
        | CliErrorKind.MissingCommand -> "expected a command"
        | CliErrorKind.MissingAlternative alternatives ->
            let names = System.String.Join(", ", alternatives)
            $"expected one of: {names}"
        | CliErrorKind.ConflictingAlternatives(first, second) ->
            $"{first} cannot be used with {second}"
        | CliErrorKind.Validation message -> message

    /// <summary>
    /// Gives the English message of an error. A value from the environment or the configuration names its source.
    /// </summary>
    /// <param name="error">The error.</param>
    let message (error: CliError) : string =
        match error.Source with
        | Some(Source.EnvironmentVariable name) ->
            $"{describe error} (from environment variable {name})"
        | Some(Source.Configuration key) -> $"{describe error} (from configuration key {key})"
        | _ -> describe error

/// Functions to read the items of an <c>Args&lt;'T&gt;</c>.
[<RequireQualifiedAccess>]
module Item =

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
