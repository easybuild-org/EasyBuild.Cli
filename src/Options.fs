namespace EasyBuild.Cli

open Parsing
open EasyBuild.Cli.Advanced

/// An option that takes a value, before a final function sets how many values it accepts.
///
/// Create it with <c>CliOption.create</c>. The final functions are <c>CliOption.required</c>, <c>CliOption.optional</c>, <c>CliOption.defaultTo</c>, <c>CliOption.many</c>, <c>CliOption.atLeastOne</c> and <c>CliOption.rest</c>.
[<NoComparison; NoEquality>]
type OptionDefinition<'T> =
    internal
        {
            /// The definition that help, completion and verification read.
            Metadata: OptionMetadata
            /// Parses the raw value.
            Value: Value<'T>
        }

/// An option without a value, before a final function sets its result.
///
/// Create it with <c>Flag.create</c>. The final functions are <c>Flag.bool</c>, <c>Flag.defaultTo</c>, <c>Flag.count</c> and <c>Flag.rest</c>.
[<NoComparison; NoEquality>]
type FlagDefinition =
    internal
        {
            /// The definition that help, completion and verification read.
            Metadata: OptionMetadata
        }

/// A positional argument, before a final function sets how many values it accepts.
///
/// Create it with <c>Argument.create</c>. The final functions are <c>Argument.required</c>, <c>Argument.optional</c>, <c>Argument.defaultTo</c>, <c>Argument.many</c> and <c>Argument.atLeastOne</c>.
[<NoComparison; NoEquality>]
type ArgumentDefinition<'T> =
    internal
        {
            /// The definition that help, completion and verification read.
            Metadata: ArgumentMetadata
            /// Parses the raw value.
            Value: Value<'T>
        }

module internal DefaultMetadata =

    let option (long: string) : OptionMetadata =
        {
            Long = long
            Aliases = []
            Short = None
            Help = ""
            Placeholder = None
            ImplicitValue = None
            Choices = []
            Hint = ValueHint.Any
            PathCompletion = None
            Complete = None
            Required = false
            Repeatable = false
            RestName = None
            Negatable = false
            EnvironmentVariable = None
            ConfigurationKey = None
            DefaultText = None
            DefaultState = None
            ValueNote = None
            ValueMistakes = []
            Hidden = false
            Deprecated = None
        }

/// Functions to define options that take a value.
[<RequireQualifiedAccess>]
module CliOption =

    /// <summary>
    /// Creates an option with its long name, for example <c>--port</c>, and the value that it takes.
    /// </summary>
    /// <param name="long">The long name, with <c>--</c>.</param>
    /// <param name="value">The value that the option takes.</param>
    let create (long: string) (value: Value<'T>) : OptionDefinition<'T> =
        {
            Metadata =
                { DefaultMetadata.option long with
                    Placeholder = Some value.Placeholder
                    Choices = value.Choices
                    Hint = value.Hint
                    PathCompletion = value.PathCompletion
                    Complete = value.Complete
                    ValueNote = value.Note
                    ValueMistakes = value.Mistakes
                }
            Value = value
        }

    let private update
        (transform: OptionMetadata -> OptionMetadata)
        (definition: OptionDefinition<'T>)
        : OptionDefinition<'T>
        =
        { definition with
            Metadata = transform definition.Metadata
        }

    /// <summary>
    /// Adds a long name that the user can type instead of <c>--lang</c>, for example <c>--language</c>.
    /// </summary>
    /// <param name="alias">The other long name, with <c>--</c>.</param>
    /// <param name="definition">The option.</param>
    let withAlias (alias: string) (definition: OptionDefinition<'T>) : OptionDefinition<'T> =
        update
            (fun metadata ->
                { metadata with
                    Aliases = metadata.Aliases @ [ alias ]
                }
            )
            definition

    /// <summary>
    /// Sets the short name, for example <c>'p'</c> for <c>-p</c>.
    /// </summary>
    /// <param name="short">The short name, without <c>-</c>.</param>
    /// <param name="definition">The option.</param>
    let withShort (short: char) (definition: OptionDefinition<'T>) : OptionDefinition<'T> =
        update
            (fun metadata ->
                { metadata with
                    Short = Some short
                }
            )
            definition

    /// <summary>
    /// Sets the description in help. The first paragraph is the short description that <c>-h</c> shows.
    /// </summary>
    /// <param name="help">The description.</param>
    /// <param name="definition">The option.</param>
    let withHelp (help: string) (definition: OptionDefinition<'T>) : OptionDefinition<'T> =
        update
            (fun metadata ->
                { metadata with
                    Help = help
                }
            )
            definition

    /// <summary>
    /// Sets the name of the value in help and error messages, for example <c>&lt;PORT&gt;</c>.
    /// </summary>
    /// <param name="placeholder">The name of the value in help.</param>
    /// <param name="definition">The option.</param>
    let withPlaceholder
        (placeholder: string)
        (definition: OptionDefinition<'T>)
        : OptionDefinition<'T>
        =
        {
            Metadata =
                { definition.Metadata with
                    Placeholder = Some placeholder
                }
            Value = Value.withPlaceholder placeholder definition.Value
        }

    /// <summary>
    /// Removes the option from help and completion. The option continues to work.
    /// </summary>
    /// <param name="definition">The option.</param>
    let hidden (definition: OptionDefinition<'T>) : OptionDefinition<'T> =
        update
            (fun metadata ->
                { metadata with
                    Hidden = true
                }
            )
            definition

    /// <summary>
    /// Shows a warning with <c>message</c> when the user passes the option. Help marks the option <c>[deprecated]</c>.
    /// </summary>
    /// <param name="message">The text after the warning, for example <c>Use '--output' instead</c>.</param>
    /// <param name="definition">The option.</param>
    let deprecated (message: string) (definition: OptionDefinition<'T>) : OptionDefinition<'T> =
        update
            (fun metadata ->
                { metadata with
                    Deprecated = Some message
                }
            )
            definition

    /// <summary>
    /// Lets the user write the option without a value, which then gives this value: <c>--pre-release</c> is the same as <c>--pre-release=beta</c>.
    ///
    /// Another value only follows <c>=</c>, or the short name in the same word: <c>--pre-release=alpha</c>, <c>-palpha</c>. In <c>--pre-release alpha</c>, <c>alpha</c> is a positional value.
    ///
    /// <c>Cli.verify</c> reports an implicit value that is not one of the keys of a <c>Value.choice</c>, or an implicit value on a <c>CliOption.rest</c> option.
    /// </summary>
    /// <param name="value">The raw value, which the value of the option parses.</param>
    /// <param name="definition">The option.</param>
    let withImplicitValue
        (value: string)
        (definition: OptionDefinition<'T>)
        : OptionDefinition<'T>
        =
        update
            (fun metadata ->
                { metadata with
                    ImplicitValue = Some value
                }
            )
            definition

    /// <summary>
    /// Reads the value from this environment variable when the command line does not give it. Help shows the variable.
    /// </summary>
    /// <param name="name">The name of the environment variable.</param>
    /// <param name="definition">The option.</param>
    let withEnvironmentVariable
        (name: string)
        (definition: OptionDefinition<'T>)
        : OptionDefinition<'T>
        =
        update
            (fun metadata ->
                { metadata with
                    EnvironmentVariable = Some name
                }
            )
            definition

    /// <summary>
    /// Reads the value from this configuration key when the command line and the environment do not give it. See <c>Cli.withConfiguration</c>.
    /// </summary>
    /// <param name="key">The configuration key.</param>
    /// <param name="definition">The option.</param>
    let withConfigurationKey
        (key: string)
        (definition: OptionDefinition<'T>)
        : OptionDefinition<'T>
        =
        update
            (fun metadata ->
                { metadata with
                    ConfigurationKey = Some key
                }
            )
            definition

    /// <summary>
    /// Accepts exactly one value. A missing value is a usage error.
    /// </summary>
    /// <param name="definition">The option.</param>
    let required (definition: OptionDefinition<'T>) : Args<'T> =
        let long = definition.Metadata.Long

        let missing () =
            Error
                [
                    CliError.create
                        (CliErrorKind.MissingRequiredOption(
                            long,
                            definition.Value.Placeholder,
                            definition.Metadata.EnvironmentVariable,
                            definition.Metadata.ConfigurationKey
                        ))
                        None
                ]

        {
            Items =
                [
                    Item.Option
                        { definition.Metadata with
                            Required = true
                        }
                ]
            Run = fun values -> parseSingle definition.Value long values missing
        }

    /// <summary>
    /// Accepts zero or one value.
    /// </summary>
    /// <param name="definition">The option.</param>
    let optional (definition: OptionDefinition<'T>) : Args<'T option> =
        let long = definition.Metadata.Long

        {
            Items = [ Item.Option definition.Metadata ]
            Run =
                fun values ->
                    match tokensOf long values with
                    | [] -> Ok None
                    | [ token ] -> parseToken definition.Value long token |> Result.map Some
                    | _ :: second :: _ ->
                        Error
                            [
                                CliError.create
                                    (CliErrorKind.RepeatedOption long)
                                    (Some second.OptionSource)
                            ]
        }

    /// <summary>
    /// Accepts zero or one value, and gives <c>defaultValue</c> when there is none. Help shows the default.
    /// </summary>
    /// <param name="defaultValue">The value when no source gives the option.</param>
    /// <param name="definition">The option.</param>
    let defaultTo (defaultValue: 'T) (definition: OptionDefinition<'T>) : Args<'T> =
        let long = definition.Metadata.Long

        {
            Items =
                [
                    Item.Option
                        { definition.Metadata with
                            DefaultText = Some(Value.format definition.Value defaultValue)
                        }
                ]
            Run = fun values -> parseSingle definition.Value long values (fun () -> Ok defaultValue)
        }

    /// <summary>
    /// Accepts the option zero or more times, and gives all the values in order.
    /// </summary>
    /// <param name="definition">The option.</param>
    let many (definition: OptionDefinition<'T>) : Args<'T list> =
        let long = definition.Metadata.Long

        {
            Items =
                [
                    Item.Option
                        { definition.Metadata with
                            Repeatable = true
                        }
                ]
            Run = fun values -> parseAll definition.Value long (tokensOf long values)
        }

    /// <summary>
    /// Accepts the option one or more times, and gives all the values in order. A missing value is a usage error.
    /// </summary>
    /// <param name="definition">The option.</param>
    let atLeastOne (definition: OptionDefinition<'T>) : Args<'T list> =
        let long = definition.Metadata.Long

        {
            Items =
                [
                    Item.Option
                        { definition.Metadata with
                            Required = true
                            Repeatable = true
                        }
                ]
            Run =
                fun values ->
                    match tokensOf long values with
                    | [] ->
                        Error
                            [
                                CliError.create
                                    (CliErrorKind.MissingRequiredOption(
                                        long,
                                        definition.Value.Placeholder,
                                        definition.Metadata.EnvironmentVariable,
                                        definition.Metadata.ConfigurationKey
                                    ))
                                    None
                            ]
                    | tokens -> parseAll definition.Value long tokens
        }

    /// <summary>
    /// Takes all the tokens after the option, also the tokens that start with <c>-</c>.
    ///
    /// The list is empty when the option is not on the command line. The option needs a minimum of one token.
    /// </summary>
    /// <param name="definition">The option.</param>
    let rest (definition: OptionDefinition<'T>) : Args<'T list> =
        let long = definition.Metadata.Long

        {
            Items =
                [
                    Item.Option
                        { definition.Metadata with
                            RestName = definition.Metadata.Placeholder
                        }
                ]
            Run = fun values -> parseAll definition.Value long (tokensOf long values)
        }

/// Functions to define options without a value.
[<RequireQualifiedAccess>]
module Flag =

    /// <summary>
    /// Creates a flag with its long name, for example <c>--verbose</c>.
    /// </summary>
    /// <param name="long">The long name, with <c>--</c>.</param>
    let create (long: string) : FlagDefinition =
        {
            Metadata = DefaultMetadata.option long
        }

    let private update
        (transform: OptionMetadata -> OptionMetadata)
        (definition: FlagDefinition)
        : FlagDefinition
        =
        {
            Metadata = transform definition.Metadata
        }

    /// <summary>
    /// Adds a long name that the user can type instead of <c>--color</c>, for example <c>--colour</c>.
    /// </summary>
    /// <param name="alias">The other long name, with <c>--</c>.</param>
    /// <param name="definition">The flag.</param>
    let withAlias (alias: string) (definition: FlagDefinition) : FlagDefinition =
        update
            (fun metadata ->
                { metadata with
                    Aliases = metadata.Aliases @ [ alias ]
                }
            )
            definition

    /// <summary>
    /// Sets the short name, for example <c>'v'</c> for <c>-v</c>.
    /// </summary>
    /// <param name="short">The short name, without <c>-</c>.</param>
    /// <param name="definition">The flag.</param>
    let withShort (short: char) (definition: FlagDefinition) : FlagDefinition =
        update
            (fun metadata ->
                { metadata with
                    Short = Some short
                }
            )
            definition

    /// <summary>
    /// Sets the description in help. The first paragraph is the short description that <c>-h</c> shows.
    /// </summary>
    /// <param name="help">The description.</param>
    /// <param name="definition">The flag.</param>
    let withHelp (help: string) (definition: FlagDefinition) : FlagDefinition =
        update
            (fun metadata ->
                { metadata with
                    Help = help
                }
            )
            definition

    /// <summary>
    /// Removes the flag from help and completion. The flag continues to work.
    /// </summary>
    /// <param name="definition">The flag.</param>
    let hidden (definition: FlagDefinition) : FlagDefinition =
        update
            (fun metadata ->
                { metadata with
                    Hidden = true
                }
            )
            definition

    /// <summary>
    /// Shows a warning with <c>message</c> when the user passes the flag. Help marks the flag <c>[deprecated]</c>.
    /// </summary>
    /// <param name="message">The text after the warning, for example <c>Use '--silent' instead</c>.</param>
    /// <param name="definition">The flag.</param>
    let deprecated (message: string) (definition: FlagDefinition) : FlagDefinition =
        update
            (fun metadata ->
                { metadata with
                    Deprecated = Some message
                }
            )
            definition

    /// <summary>
    /// Also accepts the name with <c>--no-</c> before it. This form sets the flag to false.
    /// </summary>
    /// <param name="definition">The flag.</param>
    let withNegation (definition: FlagDefinition) : FlagDefinition =
        update
            (fun metadata ->
                { metadata with
                    Negatable = true
                }
            )
            definition

    /// <summary>
    /// Reads the state from this environment variable when the command line does not give it.
    ///
    /// <c>true</c>, <c>1</c>, <c>yes</c> and <c>on</c> set the flag. <c>false</c>, <c>0</c>, <c>no</c>, <c>off</c> and an empty text clear it.
    /// </summary>
    /// <param name="name">The name of the environment variable.</param>
    /// <param name="definition">The flag.</param>
    let withEnvironmentVariable (name: string) (definition: FlagDefinition) : FlagDefinition =
        update
            (fun metadata ->
                { metadata with
                    EnvironmentVariable = Some name
                }
            )
            definition

    /// <summary>
    /// Reads the state from this configuration key when the command line and the environment do not give it.
    /// </summary>
    /// <param name="key">The configuration key.</param>
    /// <param name="definition">The flag.</param>
    let withConfigurationKey (key: string) (definition: FlagDefinition) : FlagDefinition =
        update
            (fun metadata ->
                { metadata with
                    ConfigurationKey = Some key
                }
            )
            definition

    let private state
        (long: string)
        (defaultState: bool)
        (values: ParsedValues)
        : Result<bool, CliError list>
        =
        match tokensOf long values with
        | [] -> Ok defaultState
        | tokens ->
            let token = List.last tokens

            match token.Text.ToLowerInvariant() with
            | "true"
            | "1"
            | "yes"
            | "on" -> Ok true
            | text when isOff text -> Ok false
            | _ ->
                Error
                    [
                        CliError.create
                            (CliErrorKind.InvalidValue(
                                long,
                                $"'{token.Text}' is not a boolean (true, false, 1, 0, yes, no, on, off)"
                            ))
                            (Some token.Source)
                    ]

    /// <summary>
    /// Gives <c>defaultState</c> when the flag is not set. Use it with <c>Flag.withNegation</c> for a flag that is on by default.
    /// </summary>
    /// <param name="defaultState">The state when no source sets the flag.</param>
    /// <param name="definition">The flag.</param>
    let defaultTo (defaultState: bool) (definition: FlagDefinition) : Args<bool> =
        let long = definition.Metadata.Long

        let defaultText =
            if defaultState then
                "on"
            else
                "off"

        {
            Items =
                [
                    Item.Option
                        { definition.Metadata with
                            DefaultText = Some defaultText
                            DefaultState = Some defaultState
                        }
                ]
            Run = state long defaultState
        }

    /// <summary>
    /// Gives the state of the flag: from the command line, the environment variable or the configuration key. The state is false when no source sets it.
    /// </summary>
    /// <param name="definition">The flag.</param>
    let bool (definition: FlagDefinition) : Args<bool> =
        let long = definition.Metadata.Long

        {
            Items = [ Item.Option definition.Metadata ]
            Run = state long false
        }

    /// <summary>
    /// Takes all the tokens after the flag, also the tokens that start with <c>-</c>.
    ///
    /// The result is <c>None</c> when no source sets the flag. The list is empty when the flag is the last token.
    /// </summary>
    /// <param name="name">The name of the tokens in help, for example <c>&lt;ARGS&gt;</c>.</param>
    /// <param name="definition">The flag.</param>
    let rest (name: string) (definition: FlagDefinition) : Args<string list option> =
        let long = definition.Metadata.Long

        {
            Items =
                [
                    Item.Option
                        { definition.Metadata with
                            RestName = Some name
                        }
                ]
            Run =
                fun values ->
                    match tokensOf long values with
                    | token :: _ as tokens when isFromCommandLine token ->
                        // The flag itself is true or false. The tokens after it have the source of the flag.
                        let flags, others =
                            tokens
                            |> List.partition (fun token -> token.Source = token.OptionSource)

                        if (List.last flags).Text = "true" then
                            Ok(Some(others |> List.map _.Text))
                        else
                            Ok None
                    | _ ->
                        state long false values
                        |> Result.map (fun isSet ->
                            if isSet then
                                Some []
                            else
                                None
                        )
        }

    /// <summary>
    /// Gives the number of times that the flag is on the command line. <c>-vvv</c> gives 3.
    /// </summary>
    /// <param name="definition">The flag.</param>
    let count (definition: FlagDefinition) : Args<int> =
        let long = definition.Metadata.Long

        {
            Items =
                [
                    Item.Option
                        { definition.Metadata with
                            Repeatable = true
                        }
                ]
            Run =
                fun values ->
                    match tokensOf long values with
                    // The environment and the configuration give the count as a number. The command line gives one token for each flag.
                    | [ token ] when not (isFromCommandLine token) ->
                        match System.Int32.TryParse token.Text with
                        | true, count when count >= 0 -> Ok count
                        | _ ->
                            Error
                                [
                                    CliError.create
                                        (CliErrorKind.InvalidValue(
                                            long,
                                            $"'{token.Text}' is not a count, a whole number from 0"
                                        ))
                                        (Some token.Source)
                                ]
                    | tokens ->
                        // --no-verbose removes the flags before it.
                        tokens
                        |> List.rev
                        |> List.takeWhile (fun token -> token.Text <> "false")
                        |> List.length
                        |> Ok
        }

/// Functions to define positional arguments.
[<RequireQualifiedAccess>]
module Argument =

    /// <summary>
    /// Creates a positional argument with its name in help, for example <c>&lt;PROJECT&gt;</c>, and the value that it takes.
    /// </summary>
    /// <param name="name">The name in help, for example <c>&lt;PROJECT&gt;</c>.</param>
    /// <param name="value">The value that the argument takes.</param>
    let create (name: string) (value: Value<'T>) : ArgumentDefinition<'T> =
        {
            Metadata =
                {
                    Name = name
                    Help = ""
                    Choices = value.Choices
                    Hint = value.Hint
                    PathCompletion = value.PathCompletion
                    Complete = value.Complete
                    Required = false
                    Repeatable = false
                    DefaultText = None
                    ValueNote = value.Note
                    ValueMistakes = value.Mistakes
                }
            Value = value
        }

    /// <summary>
    /// Sets the description in help.
    /// </summary>
    /// <param name="help">The description.</param>
    /// <param name="definition">The argument.</param>
    let withHelp (help: string) (definition: ArgumentDefinition<'T>) : ArgumentDefinition<'T> =
        { definition with
            Metadata =
                { definition.Metadata with
                    Help = help
                }
        }

    /// <summary>
    /// Accepts exactly one value. A missing value is a usage error.
    /// </summary>
    /// <param name="definition">The argument.</param>
    let required (definition: ArgumentDefinition<'T>) : Args<'T> =
        let name = definition.Metadata.Name

        let missing () =
            Error [ CliError.create (CliErrorKind.MissingRequiredArgument name) None ]

        {
            Items =
                [
                    Item.Argument
                        { definition.Metadata with
                            Required = true
                        }
                ]
            Run = fun values -> parseSingle definition.Value name values missing
        }

    /// <summary>
    /// Accepts zero or one value.
    /// </summary>
    /// <param name="definition">The argument.</param>
    let optional (definition: ArgumentDefinition<'T>) : Args<'T option> =
        let name = definition.Metadata.Name

        {
            Items = [ Item.Argument definition.Metadata ]
            Run =
                fun values ->
                    // The tokenizer gives an argument at most one token, except Argument.many and Argument.atLeastOne.
                    match tokensOf name values with
                    | [ token ] -> parseToken definition.Value name token |> Result.map Some
                    | _ -> Ok None
        }

    /// <summary>
    /// Accepts zero or one value, and gives <c>defaultValue</c> when there is none. Help shows the default.
    /// </summary>
    /// <param name="defaultValue">The value when no value is given.</param>
    /// <param name="definition">The argument.</param>
    let defaultTo (defaultValue: 'T) (definition: ArgumentDefinition<'T>) : Args<'T> =
        let name = definition.Metadata.Name

        {
            Items =
                [
                    Item.Argument
                        { definition.Metadata with
                            DefaultText = Some(Value.format definition.Value defaultValue)
                        }
                ]
            Run = fun values -> parseSingle definition.Value name values (fun () -> Ok defaultValue)
        }

    /// <summary>
    /// Takes all the remaining positional values. It must be the last argument.
    /// </summary>
    /// <param name="definition">The argument.</param>
    let many (definition: ArgumentDefinition<'T>) : Args<'T list> =
        let name = definition.Metadata.Name

        {
            Items =
                [
                    Item.Argument
                        { definition.Metadata with
                            Repeatable = true
                        }
                ]
            Run = fun values -> parseAll definition.Value name (tokensOf name values)
        }

    /// <summary>
    /// Takes all the remaining positional values, with at least one. It must be the last argument.
    /// </summary>
    /// <param name="definition">The argument.</param>
    let atLeastOne (definition: ArgumentDefinition<'T>) : Args<'T list> =
        let name = definition.Metadata.Name

        {
            Items =
                [
                    Item.Argument
                        { definition.Metadata with
                            Required = true
                            Repeatable = true
                        }
                ]
            Run =
                fun values ->
                    match tokensOf name values with
                    | [] ->
                        Error [ CliError.create (CliErrorKind.MissingRequiredArgument name) None ]
                    | tokens -> parseAll definition.Value name tokens
        }
