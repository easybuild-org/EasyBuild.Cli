namespace EasyBuild.Cli

open System
open EasyBuild.Cli.Advanced

[<RequireQualifiedAccess>]
type internal BuiltInOption =
    | Help
    | Version

[<RequireQualifiedAccess>]
type internal BuiltInCommand =
    | Help
    | Completion

module internal BuiltIn =

    let shortHelp = 'h'

    let optionName (option: BuiltInOption) =
        match option with
        | BuiltInOption.Help -> "--help"
        | BuiltInOption.Version -> "--version"

    let commandName (command: BuiltInCommand) =
        match command with
        | BuiltInCommand.Help -> "help"
        | BuiltInCommand.Completion -> "completion"

    /// The hidden root command that the completion scripts call.
    let completeCommand = "__complete"

    // --version only works before the first command name.
    let allowsVersion (hasVersion: bool) (namesCommand: bool) = hasVersion && not namesCommand

    let options (hasVersion: bool) (namesCommand: bool) : BuiltInOption list =
        [
            BuiltInOption.Help
            if allowsVersion hasVersion namesCommand then
                BuiltInOption.Version
        ]

    let rootCommands (hasHelpCommand: bool) : BuiltInCommand list =
        [
            if hasHelpCommand then
                BuiltInCommand.Help
            BuiltInCommand.Completion
        ]

    let tryRootCommand (hasHelpCommand: bool) (text: string) : BuiltInCommand option =
        rootCommands hasHelpCommand
        |> List.tryFind (fun command -> commandName command = text)

    let isHelp (text: string) =
        text = optionName BuiltInOption.Help || text = "-" + string shortHelp

    /// True for <c>-h</c>, also bundled with known short options: <c>-vh</c>, <c>-hv</c>, <c>-hp80</c>.
    let isShortHelp (options: OptionMetadata list) (text: string) : bool =
        let rec shorts (index: int) (seenHelp: bool) =
            if index >= text.Length then
                seenHelp
            elif text.[index] = shortHelp then
                shorts (index + 1) true
            else
                match OptionMetadata.tryFindShort text.[index] options with
                | Some metadata when metadata.Placeholder.IsNone -> shorts (index + 1) seenHelp
                | Some _ -> seenHelp
                | None -> false

        text.StartsWith("-", StringComparison.Ordinal)
        && text.Length > 1
        && not (text.StartsWith("--", StringComparison.Ordinal))
        && shorts 1 false

    let isHelpAmong (options: OptionMetadata list) (text: string) =
        text = optionName BuiltInOption.Help || isShortHelp options text
