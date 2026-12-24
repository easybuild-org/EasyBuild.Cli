namespace EasyBuild.Cli

/// The definition of a CLI.
///
/// <c>'Globals</c> is the value of the global options. <c>'Command</c> is the value of the command that the user runs.
[<NoComparison; NoEquality>]
type Cli<'Globals, 'Command> =
    internal
        {
            /// The program name in help and in error messages.
            Name: string
            /// The text that <c>--version</c> shows.
            Version: string option
            /// The description at the top of the root help.
            Description: string
            /// The global options. The user can give them before or after the command.
            Globals: Args<'Globals>
            /// The commands, or the options and arguments of a CLI without commands.
            Root: Node<'Command>
            /// Reads a configuration key. See <c>CliOption.withConfigurationKey</c>.
            Configuration: string -> string option
            /// True when <c>help</c> is a command of the root.
            HelpCommand: bool
        }

/// The quantity of help text.
[<RequireQualifiedAccess>]
type HelpDetail =
    /// The first paragraph of each description. <c>-h</c> shows it.
    | Short
    /// The full descriptions, the environment variables, the defaults and the examples. <c>--help</c> shows it.
    | Long

/// A shell that the library generates completion scripts for.
[<RequireQualifiedAccess>]
type Shell =
    /// Bash (<c>bash</c>).
    | Bash
    /// Zsh (<c>zsh</c>).
    | Zsh
    /// Fish (<c>fish</c>).
    | Fish
    /// PowerShell (<c>pwsh</c>).
    | PowerShell

/// Functions for supported shells.
[<RequireQualifiedAccess>]
module Shell =

    /// All shells supported by the <c>completion</c> command.
    let all: Shell list =
        [
            Shell.Bash
            Shell.Zsh
            Shell.Fish
            Shell.PowerShell
        ]

    /// <summary>
    /// Gives the command-line name of a shell (<c>bash</c>, <c>zsh</c>, <c>fish</c>, or <c>pwsh</c>).
    /// </summary>
    /// <param name="shell">The shell.</param>
    let name (shell: Shell) : string =
        match shell with
        | Shell.Bash -> "bash"
        | Shell.Zsh -> "zsh"
        | Shell.Fish -> "fish"
        | Shell.PowerShell -> "pwsh"

/// What the command line asks for.
[<RequireQualifiedAccess>]
type CliResult<'Globals, 'Command> =
    /// Run a command with these values. <c>warnings</c> are the deprecation warnings of the command line, as <c>Report.deprecations</c> gives them.
    | Parsed of globals: 'Globals * command: 'Command * warnings: string list
    /// Show the help of the command at <c>path</c>.
    | ShowHelp of path: string list * detail: HelpDetail
    /// Show the version.
    | ShowVersion of version: string
    /// Show the completion script for <c>shell</c>. The script registers the completion under <c>commandName</c>.
    | ShowCompletionScript of shell: Shell * commandName: string
    /// Give completion candidates for the words. The shell script sends this request.
    | Complete of words: string list

/// The kinds of mistakes in the definition of a CLI.
[<RequireQualifiedAccess>]
type CliProblemKind =
    /// Two options with the same long name, also between a global option and a command option.
    | DuplicateOption of name: string
    /// Two options with the same short name.
    | DuplicateShortOption of short: char
    /// An option named <c>--help</c>, <c>-h</c>, or <c>--version</c> on a CLI with a version.
    | ReservedOption of name: string
    /// A long name that does not start with <c>--</c> or that contains a space or <c>=</c>, or the short name <c>-</c>.
    | InvalidOptionName of name: string
    /// A required positional argument after an optional one.
    | RequiredAfterOptional of name: string
    /// A repeatable argument or an <c>Args.rest</c> that is not the last argument.
    | NotLast of name: string
    /// A positional argument in the global options.
    | GlobalArgument of name: string
    /// Two positional arguments with the same name.
    | DuplicateArgument of name: string
    /// A positional argument name that is empty or whitespace.
    | InvalidArgumentName of name: string
    /// An option <c>--no-x</c> next to a negatable flag <c>--x</c>, which the user can then not negate.
    | UnreachableOption of name: string * negatable: string
    /// A flag with <c>Flag.defaultTo true</c> and without <c>Flag.withNegation</c>, environment variable or configuration key, which the user can never turn off.
    | UnnegatableDefaultTrue of name: string
    /// A program name that is empty or whitespace.
    | InvalidCliName of name: string
    /// A command name or alias that is empty, starts with <c>-</c> or contains a space.
    | InvalidCommandName of name: string
    /// Two commands with the same name or alias in one group.
    | DuplicateCommand of name: string
    /// A root command named <c>completion</c> or <c>__complete</c>, or <c>help</c> on a CLI with <c>Cli.withHelpCommand</c>.
    | ReservedCommand of name: string
    /// A group without commands.
    | EmptyGroup
    /// More than one default command in one group.
    | MultipleDefaultCommands of names: string list
    /// A mistake in the value of an option or an argument, for example a <c>Value.between</c> with a minimum larger than its maximum.
    | InvalidValue of name: string * reason: string

/// A mistake in the definition of a CLI.
type CliProblem =
    {
        /// The path of the command that contains the mistake. The root has an empty path.
        Path: string list
        /// What is wrong.
        Kind: CliProblemKind
    }

/// Functions for mistakes in the definition of a CLI.
[<RequireQualifiedAccess>]
module CliProblem =

    /// <summary>
    /// Gives the English message of a problem, after the CLI name and the command path. A blank CLI name is left out.
    /// </summary>
    /// <param name="cliName">The program name.</param>
    /// <param name="problem">The problem.</param>
    let message (cliName: string) (problem: CliProblem) : string =
        let text =
            match problem.Kind with
            | CliProblemKind.DuplicateOption name -> $"option {name} is defined more than once"
            | CliProblemKind.DuplicateShortOption short ->
                "short option -" + string short + " is defined more than once"
            | CliProblemKind.ReservedOption name -> $"option {name} is reserved by the CLI"
            | CliProblemKind.InvalidOptionName name ->
                $"option name '{name}' is invalid, a long name starts with -- and contains no space or =, and a short name is not -"
            | CliProblemKind.RequiredAfterOptional name ->
                $"required argument {name} comes after an optional one"
            | CliProblemKind.NotLast name ->
                $"{name} takes the remaining values, so it must be the last argument"
            | CliProblemKind.GlobalArgument name ->
                $"global options cannot have the positional argument {name}"
            | CliProblemKind.DuplicateArgument name -> $"argument {name} is defined more than once"
            | CliProblemKind.InvalidArgumentName name ->
                $"argument name '{name}' is invalid, a name is not blank"
            | CliProblemKind.UnreachableOption(name, negatable) ->
                $"option {name} hides the negation of {negatable}"
            | CliProblemKind.UnnegatableDefaultTrue name ->
                $"flag {name} defaults to true without Flag.withNegation, so the user cannot turn it off"
            | CliProblemKind.InvalidCliName name ->
                $"program name '{name}' is invalid, a name is not blank"
            | CliProblemKind.InvalidCommandName name ->
                $"command name '{name}' is invalid, a name is not blank, does not start with - and contains no space"
            | CliProblemKind.DuplicateCommand name ->
                $"command name or alias '{name}' is used more than once"
            | CliProblemKind.ReservedCommand name -> $"command name '{name}' is reserved by the CLI"
            | CliProblemKind.EmptyGroup -> "the group has no commands"
            | CliProblemKind.MultipleDefaultCommands names ->
                let quoted = String.concat ", " (names |> List.map (fun name -> $"'{name}'"))
                $"only one command can be the default, but {quoted} are"
            | CliProblemKind.InvalidValue(name, reason) -> $"{name}: {reason}"

        let prefix =
            if System.String.IsNullOrWhiteSpace cliName then
                String.concat " " problem.Path
            else
                String.concat " " (cliName :: problem.Path)

        if prefix = "" then
            text
        else
            prefix + ": " + text

module internal CompletionCommand =

    let args: Args<Shell * string option> =
        args {
            let! shell =
                Argument.create
                    "<SHELL>"
                    (Value.choice (Shell.all |> List.map (fun shell -> Shell.name shell, shell)))
                |> Argument.withHelp "Shell to print the completion script for"
                |> Argument.required

            and! commandName =
                CliOption.create
                    "--as"
                    (Value.string
                     |> Value.validate (fun name ->
                         if
                             System.String.IsNullOrEmpty name
                             || Seq.exists System.Char.IsWhiteSpace name
                         then
                             Error
                                 $"'{name}' is invalid, a name is not blank and contains no space"
                         else
                             Ok name
                     )
                     |> Value.withPlaceholder "<NAME>")
                |> CliOption.withHelp "Register the completion under this command name"
                |> CliOption.optional

            return shell, commandName
        }
