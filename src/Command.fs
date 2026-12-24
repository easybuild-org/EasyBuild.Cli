namespace EasyBuild.Cli

open System.Threading
open System.Threading.Tasks

/// A command of the CLI. It has options and arguments, or it contains other commands.
[<NoComparison; NoEquality>]
type Command<'T> =
    internal
        {
            /// The name that the user types.
            Name: string
            /// The description in help. The first paragraph is the short description.
            Description: string
            /// Other names that the user can type.
            Aliases: string list
            /// Command lines that long help shows.
            Examples: string list
            /// True when help and completion do not show the command.
            Hidden: bool
            /// The message that the CLI shows when the user runs the command.
            Deprecated: string option
            /// True when the command runs when the user gives its group no command name.
            IsDefault: bool
            /// True when the parser reads all the tokens after the first positional value as positional values.
            StopAtFirstPositional: bool
            /// The options and arguments, or the commands of the group.
            Node: Node<'T>
        }

/// The content of a command.
and [<RequireQualifiedAccess; NoComparison; NoEquality>] Node<'T> =
    /// A command that has options and arguments.
    | Leaf of Args<'T>
    /// A command that contains other commands.
    | Group of Command<'T> list

/// Functions to create and configure commands.
[<RequireQualifiedAccess>]
module Command =

    let private make (name: string) (node: Node<'T>) : Command<'T> =
        {
            Name = name
            Description = ""
            Aliases = []
            Examples = []
            Hidden = false
            Deprecated = None
            IsDefault = false
            StopAtFirstPositional = false
            Node = node
        }

    /// <summary>
    /// Creates a command with options and arguments.
    /// </summary>
    /// <param name="name">The name that the user types.</param>
    /// <param name="args">The options and arguments of the command.</param>
    let create (name: string) (args: Args<'T>) : Command<'T> = make name (Node.Leaf args)

    /// <summary>
    /// Creates a command that contains other commands.
    /// </summary>
    /// <param name="name">The name that the user types.</param>
    /// <param name="commands">The commands of the group.</param>
    let group (name: string) (commands: Command<'T> list) : Command<'T> =
        make name (Node.Group commands)

    /// <summary>
    /// Transforms the value of the command and of all the commands that it contains.
    /// </summary>
    /// <param name="mapping">The function that transforms the value of the command.</param>
    /// <param name="command">The command.</param>
    let rec map (mapping: 'T -> 'U) (command: Command<'T>) : Command<'U> =
        {
            Name = command.Name
            Description = command.Description
            Aliases = command.Aliases
            Examples = command.Examples
            Hidden = command.Hidden
            Deprecated = command.Deprecated
            IsDefault = command.IsDefault
            StopAtFirstPositional = command.StopAtFirstPositional
            Node =
                match command.Node with
                | Node.Leaf args -> Node.Leaf(Args.map mapping args)
                | Node.Group children -> Node.Group(children |> List.map (map mapping))
        }

    /// <summary>
    /// Sets the description in help. The first paragraph is the short description that <c>-h</c> shows.
    /// </summary>
    /// <param name="help">The description.</param>
    /// <param name="command">The command.</param>
    let withHelp (help: string) (command: Command<'T>) : Command<'T> =
        { command with
            Description = help
        }

    /// <summary>
    /// Adds a name that the user can type instead of the command name.
    /// </summary>
    /// <param name="alias">The other name.</param>
    /// <param name="command">The command.</param>
    let withAlias (alias: string) (command: Command<'T>) : Command<'T> =
        { command with
            Aliases = command.Aliases @ [ alias ]
        }

    /// <summary>
    /// Adds a command line to the examples of long help.
    /// </summary>
    /// <param name="example">The command line.</param>
    /// <param name="command">The command.</param>
    let withExample (example: string) (command: Command<'T>) : Command<'T> =
        { command with
            Examples = command.Examples @ [ example ]
        }

    /// <summary>
    /// Removes the command from help and completion. The command continues to run.
    /// </summary>
    /// <param name="command">The command.</param>
    let hidden (command: Command<'T>) : Command<'T> =
        { command with
            Hidden = true
        }

    /// <summary>
    /// Shows a warning with <c>message</c> when the user runs the command. Help marks the command <c>[deprecated]</c>.
    /// </summary>
    /// <param name="message">The text after the warning, for example <c>Use 'pack' instead</c>.</param>
    /// <param name="command">The command.</param>
    let deprecated (message: string) (command: Command<'T>) : Command<'T> =
        { command with
            Deprecated = Some message
        }

    /// <summary>
    /// Runs the command when the user gives its group, or the CLI, no command name. Help marks it <c>[default]</c>.
    ///
    /// The command also runs when the first token is not a command name. That token goes to the command.
    /// </summary>
    /// <param name="command">The command.</param>
    let asDefault (command: Command<'T>) : Command<'T> =
        { command with
            IsDefault = true
        }

    /// <summary>
    /// Reads all the tokens after the first positional value as positional values, also the tokens that start with <c>-</c>.
    /// </summary>
    /// <param name="command">The command.</param>
    let stopParsingAtFirstPositional (command: Command<'T>) : Command<'T> =
        { command with
            StopAtFirstPositional = true
        }

    /// <summary>
    /// True when <c>text</c> is the name or an alias of the command.
    /// </summary>
    /// <param name="text">The text that the user typed.</param>
    /// <param name="command">The command.</param>
    let internal matches (text: string) (command: Command<'T>) : bool =
        command.Name = text
        || command.Aliases |> List.exists (fun alias -> alias = text)

    /// <summary>
    /// Attaches a handler to a command. Run the CLI with <c>Cli.runHandlers</c>.
    /// </summary>
    /// <param name="handler">The function that receives the global options, the value of the command and the cancellation token, and gives the exit code.</param>
    /// <param name="command">The command.</param>
    let handle
        (handler: 'Globals -> 'T -> CancellationToken -> Task<int>)
        (command: Command<'T>)
        : Command<'Globals -> CancellationToken -> Task<int>>
        =
        map (fun value globals cancellationToken -> handler globals value cancellationToken) command
