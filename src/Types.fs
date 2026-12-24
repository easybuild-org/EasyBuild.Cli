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
    /// A required option that has no value, with its environment variable and configuration key if it has them.
    | MissingRequiredOption of
        name: string *
        placeholder: string *
        environmentVariable: string option *
        configurationKey: string option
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
    /// A message from <c>Args.validate</c> or <c>Args.tryMap</c>.
    | Validation of message: string

/// A usage error.
type CliError =
    {
        /// What is wrong.
        Kind: CliErrorKind
        /// Where the wrong value comes from, when it is known.
        Source: Source option
    }

module internal ControlCharacters =

    let visible (character: char) : string =
        match character with
        | '\n' -> "\\n"
        | '\r' -> "\\r"
        | '\t' -> "\\t"
        | character when System.Char.IsControl character -> "\\x" + (int character).ToString("x2")
        | character -> string character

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
        | CliErrorKind.MissingRequiredOption(name, placeholder, None, None) ->
            $"missing required option {name} {placeholder}"
        | CliErrorKind.MissingRequiredOption(name, placeholder, Some variable, None) ->
            $"missing required option {name} {placeholder} (or set {variable})"
        | CliErrorKind.MissingRequiredOption(name, placeholder, None, Some key) ->
            $"missing required option {name} {placeholder} (or set configuration key {key})"
        | CliErrorKind.MissingRequiredOption(name, placeholder, Some variable, Some key) ->
            $"missing required option {name} {placeholder} (or set {variable} or configuration key {key})"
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
    /// Gives the English message of an error. A value from the environment or the configuration names its source. Control characters other than a line break are written as escapes, for example <c>\x1b</c>.
    /// </summary>
    /// <param name="error">The error.</param>
    let message (error: CliError) : string =
        let text =
            match error.Source with
            | Some(Source.EnvironmentVariable name) ->
                $"{describe error} (from environment variable {name})"
            | Some(Source.Configuration key) -> $"{describe error} (from configuration key {key})"
            | _ -> describe error

        Description.normalize text
        |> String.collect (fun character ->
            if character = '\n' then
                "\n"
            else
                ControlCharacters.visible character
        )
