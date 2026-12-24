namespace EasyBuild.Cli

open System
open Scriptorium
open EasyBuild.Cli.Advanced

/// The functions that decorate parts of help and error output, for example with colors.
type TextStyle =
    {
        /// Decorates a section heading.
        Heading: string -> string
        /// Decorates an option, argument or command name.
        Label: string -> string
        /// Decorates the <c>error:</c> prefix.
        Error: string -> string
        /// Decorates the <c>warning:</c> prefix.
        Warning: string -> string
        /// Decorates the marks under the wrong token in an error report.
        Pointer: string -> string
        /// Decorates a suggestion in an error report.
        Hint: string -> string
    }

/// Text styles.
[<RequireQualifiedAccess>]
module TextStyle =

    /// Writes the text without decoration.
    let plain =
        {
            Heading = id
            Label = id
            Error = id
            Warning = id
            Pointer = id
            Hint = id
        }

    /// Writes headings, labels, errors, warnings and hints with ANSI colors.
    let colored: TextStyle =
        {
            Heading = Ink.underline >> Ink.bold
            Label = Ink.bold
            Error = Ink.red >> Ink.bold
            Warning = Ink.yellow >> Ink.bold
            Pointer = Ink.red
            Hint = Ink.green
        }

/// One line of a help section.
type HelpEntry =
    {
        /// The option, argument or command, for example <c>-p, --port &lt;PORT&gt;</c>.
        Label: string
        /// The description, with the details in brackets.
        Description: string
    }

/// A section of a help page.
type HelpSection =
    {
        /// The heading, for example <c>Options</c>.
        Heading: string
        /// The lines of the section, in groups. Help writes a blank line between two groups.
        Groups: HelpEntry list list
        /// Whether help wraps the descriptions at the width. The commands in the <c>Install</c> section of <c>completion</c> are not wrapped.
        Wrap: bool
    }

/// The content of a help page. <c>Help.render</c> writes it as text.
type HelpPage =
    {
        /// The description of the command.
        Description: string
        /// The usage line. A group with a default command has two lines.
        Usage: string
        /// The sections, in order.
        Sections: HelpSection list
        /// The examples. Only long help has examples.
        Examples: string list
    }

/// Functions to make and write help pages.
[<RequireQualifiedAccess>]
module Help =

    let private entry (label: string) (description: string) : HelpEntry =
        {
            Label = label
            Description = description
        }

    let private groupedSection (heading: string) (groups: HelpEntry list list) : HelpSection list =
        match groups |> List.filter (List.isEmpty >> not) with
        | [] -> []
        | groups ->
            [
                {
                    Heading = heading
                    Groups = groups
                    Wrap = true
                }
            ]

    let private section (heading: string) (entries: HelpEntry list) : HelpSection list =
        groupedSection heading [ entries ]

    let private describe (detail: HelpDetail) (text: string) =
        match detail with
        | HelpDetail.Short -> Description.firstParagraph text
        | HelpDetail.Long -> Description.normalize text

    type private OptionLine =
        {
            Short: char option
            Label: string
            Description: string
        }

    let private builtIn (short: char option) (label: string) (description: string) : OptionLine =
        {
            Short = short
            Label = label
            Description = description
        }

    let private optionLine (detail: HelpDetail) (metadata: OptionMetadata) : OptionLine =
        let long =
            OptionMetadata.names metadata
            |> List.map (fun name ->
                if metadata.Negatable then
                    "--[no-]" + OptionMetadata.withoutDashes name
                else
                    name
            )
            |> String.concat ", "

        let showChoices =
            not metadata.Choices.IsEmpty
            && metadata.Placeholder <> Some("<" + String.Join("|", metadata.Choices) + ">")

        let details =
            [
                if metadata.Deprecated.IsSome then
                    "[deprecated]"

                let help = describe detail metadata.Help

                if not (String.IsNullOrEmpty help) then
                    help

                if metadata.Required then
                    "[required]"

                if showChoices then
                    "[possible values: " + String.Join(", ", metadata.Choices) + "]"

                match metadata.ValueNote with
                | Some text -> $"[{text}]"
                | None -> ()

                if detail = HelpDetail.Long then
                    match metadata.DefaultText with
                    | Some text when text <> "" -> $"[default: {text}]"
                    | _ -> ()

                    match metadata.EnvironmentVariable with
                    | Some name -> $"[env: {name}]"
                    | None -> ()
            ]

        {
            Short = metadata.Short
            Label =
                match metadata.Placeholder, metadata.RestName with
                | Some placeholder, Some _ -> $"{long} {placeholder}..."
                | None, Some name -> $"{long} [{name}...]"
                | Some placeholder, None when metadata.ImplicitValue.IsSome ->
                    $"{long}[={placeholder}]"
                | Some placeholder, None -> long + " " + placeholder
                | None, None -> long
            Description = String.Join(" ", details)
        }

    let private optionGroups (groups: OptionLine list list) : HelpEntry list list =
        let anyShort = groups |> List.exists (List.exists _.Short.IsSome)

        groups
        |> List.map (
            List.map (fun line ->
                match line.Short with
                | Some short -> entry ("-" + string short + ", " + line.Label) line.Description
                // Aligns with the labels that start with "-p, ".
                | None when anyShort -> entry ("    " + line.Label) line.Description
                | None -> entry line.Label line.Description
            )
        )

    let private visible (options: OptionMetadata list) =
        options |> List.filter (fun metadata -> not metadata.Hidden)

    let private optionGroupSection
        (detail: HelpDetail)
        (heading: string)
        (groups: OptionMetadata list list)
        =
        groups
        |> List.map (visible >> List.map (optionLine detail))
        |> optionGroups
        |> groupedSection heading

    let private optionSection
        (detail: HelpDetail)
        (heading: string)
        (options: OptionMetadata list)
        =
        optionGroupSection detail heading [ options ]

    /// The options that are not in a group. Only these can be required on their own.
    let rec private alwaysPresent (items: Item list) : OptionMetadata list =
        items
        |> List.collect (
            function
            | Item.Option metadata -> [ metadata ]
            | Item.Section(_, children) -> alwaysPresent children
            | Item.Exclusive _
            | Item.AllOrNone _
            | Item.Argument _
            | Item.Rest _ -> []
        )

    /// A required argument in a group is required only when the group is in use.
    let rec private usageArguments (items: Item list) : ArgumentMetadata list =
        let inGroup children =
            usageArguments children
            |> List.map (fun argument ->
                { argument with
                    Required = false
                }
            )

        items
        |> List.collect (
            function
            | Item.Argument metadata -> [ metadata ]
            | Item.Section(_, children) -> usageArguments children
            | Item.AllOrNone children -> inGroup children
            | Item.Exclusive alternatives -> alternatives |> List.collect inGroup
            | Item.Option _
            | Item.Rest _ -> []
        )

    let private usageOf (items: Item list) =
        [
            for metadata in alwaysPresent items do
                if not metadata.Hidden then
                    match metadata.Required, metadata.Placeholder with
                    | true, Some placeholder when metadata.ImplicitValue.IsSome ->
                        $"{metadata.Long}[={placeholder}]"
                    | true, Some placeholder -> metadata.Long + " " + placeholder
                    | true, None -> metadata.Long
                    | false, _ -> ()
            for argument in usageArguments items do
                match argument.Required, argument.Repeatable with
                | true, true -> argument.Name + "..."
                | true, false -> argument.Name
                | false, true -> $"[{argument.Name}...]"
                | false, false -> $"[{argument.Name}]"
            match Item.rest items with
            | Some name -> $"[{name}...]"
            | None -> ()
        ]

    let private argumentSection (detail: HelpDetail) (items: Item list) =
        Item.arguments items
        |> List.map (fun argument ->
            let details =
                [
                    let help = describe detail argument.Help

                    if not (String.IsNullOrEmpty help) then
                        help

                    match argument.Choices with
                    | [] -> ()
                    | choices -> "[possible values: " + String.Join(", ", choices) + "]"

                    match argument.ValueNote with
                    | Some text -> $"[{text}]"
                    | None -> ()

                    if detail = HelpDetail.Long then
                        match argument.DefaultText with
                        | Some text when text <> "" -> $"[default: {text}]"
                        | _ -> ()
                ]

            entry argument.Name (String.Join(" ", details))
        )
        |> section "Arguments"

    let private directOptions (items: Item list) =
        items
        |> List.choose (
            function
            | Item.Option metadata when not metadata.Hidden -> Some metadata
            | _ -> None
        )

    /// A required option in a group is required only when the group is in use.
    let private inGroup (options: OptionMetadata list) =
        options
        |> List.map (fun metadata ->
            { metadata with
                Required = false
            }
        )

    let rec private alternativeOptions (alternatives: Item list list) =
        alternatives
        |> List.collect (
            function
            | [ Item.Exclusive nested ]
            | [ Item.Section(_, [ Item.Exclusive nested ]) ] -> alternativeOptions nested
            | alternative -> [ Item.options alternative ]
        )

    let private alternativeGroups (alternatives: Item list list) =
        let groups = alternativeOptions alternatives

        if groups |> List.exists (fun options -> (visible options).Length > 1) then
            groups
        else
            [ List.concat groups ]

    let rec private groupSections (detail: HelpDetail) (heading: string) (items: Item list) =
        let group suffix groups =
            optionGroupSection detail $"{heading} ({suffix})" (groups |> List.map inGroup)

        items
        |> List.collect (
            function
            | Item.Exclusive alternatives -> group "one of" (alternativeGroups alternatives)
            // Args.optional (Args.oneOf [ ... ])
            | Item.AllOrNone [ Item.Exclusive alternatives ] ->
                group "at most one of" (alternativeGroups alternatives)
            | Item.AllOrNone [ Item.Section(heading, children) ] ->
                groupSections detail heading [ Item.AllOrNone children ]
            | Item.AllOrNone children -> group "all or none" [ Item.options children ]
            | Item.Section(heading, children) ->
                optionSection detail heading (directOptions children)
                @ groupSections detail heading children
            | Item.Option _
            | Item.Argument _
            | Item.Rest _ -> []
        )

    let private helpLine = builtIn (Some 'h') "--help" "Show help"

    let private completionDescription = "Print the shell completion script"

    let private commandDescription (command: Command<'T>) =
        let description =
            match command.Deprecated with
            | Some _ -> ("[deprecated] " + Description.firstParagraph command.Description).TrimEnd()
            | None -> Description.firstParagraph command.Description

        if command.IsDefault then
            (description + " [default]").TrimStart()
        else
            description

    let private pageDescription
        (detail: HelpDetail)
        (description: string)
        (deprecated: string option)
        =
        let description = describe detail description

        match deprecated with
        | Some message when String.IsNullOrEmpty description -> $"Deprecated: {message}"
        | Some message -> $"{description}\n\nDeprecated: {message}"
        | None -> description

    let private installSection (detail: HelpDetail) (commandName: string) =
        match detail with
        | HelpDetail.Short -> []
        | HelpDetail.Long when Seq.exists Char.IsWhiteSpace commandName -> []
        | HelpDetail.Long ->
            section
                "Install"
                [
                    for shell in Shell.all do
                        let invocation = CompletionInstall.invocation commandName shell commandName

                        entry
                            (Shell.name shell)
                            (CompletionInstall.steps shell invocation commandName
                             |> String.concat "\n")
                ]
            |> List.map (fun installSection ->
                { installSection with
                    Wrap = false
                }
            )

    /// <summary>
    /// Makes the help page of the command at <c>path</c>.
    ///
    /// The function reads the definition of the CLI. It does not parse a command line.
    /// </summary>
    /// <exception cref="System.ArgumentException">The path does not name a command.</exception>
    /// <param name="cli">The CLI.</param>
    /// <param name="detail">The quantity of help text.</param>
    /// <param name="path">The names of the commands, from the root. The root help has an empty path.</param>
    let page (cli: Cli<'Globals, 'Command>) (detail: HelpDetail) (path: string list) : HelpPage =
        let globalOptions = Item.options cli.Globals.Items

        let resolution =
            Resolve.resolve globalOptions false false false cli.Root (Resolve.tokens path)

        let usagePrefix = String.Join(" ", cli.Name :: Resolve.commandPath resolution)

        let globalSection =
            optionSection detail "Global options" (directOptions cli.Globals.Items)
            @ groupSections detail "Global options" cli.Globals.Items

        let usageWith (items: Item list) (others: string list) =
            String.Join(
                " ",
                usagePrefix :: "[OPTIONS]" :: usageOf (cli.Globals.Items @ items) @ others
            )

        let ownOptions (items: Item list) (builtIns: OptionLine list) =
            [ (directOptions items |> List.map (optionLine detail)) @ builtIns ]
            |> optionGroups
            |> groupedSection "Options"

        let builtIns =
            BuiltIn.options cli.Version.IsSome resolution.NamesCommand
            |> List.map (
                function
                | BuiltInOption.Help -> helpLine
                | BuiltInOption.Version -> builtIn None "--version" "Show the version"
            )

        let leafPage description deprecated examples (items: Item list) =
            {
                Description = pageDescription detail description deprecated
                Usage = usageWith items []
                Sections =
                    argumentSection detail items
                    @ ownOptions items builtIns
                    @ groupSections detail "Options" items
                    @ globalSection
                Examples =
                    match detail with
                    | HelpDetail.Short -> []
                    | HelpDetail.Long -> examples
            }

        let groupPage description deprecated examples (commands: Command<'Command> list) isRoot =
            let commandEntries =
                [
                    for command in commands do
                        if not command.Hidden then
                            entry
                                (String.Join(", ", command.Name :: command.Aliases))
                                (commandDescription command)
                    if isRoot then
                        for command in BuiltIn.rootCommands cli.HelpCommand do
                            match command with
                            | BuiltInCommand.Help -> entry "help" "Show the help of a command"
                            | BuiltInCommand.Completion -> entry "completion" completionDescription
                ]

            let commandUsage = usageWith [] [ "<COMMAND>" ]

            let usage, defaultItems, defaultExamples =
                match Resolve.defaultLeaf commands with
                | Some(command, args) ->
                    usageWith args.Items [] + "\n" + commandUsage, args.Items, command.Examples
                | None -> commandUsage, [], []

            {
                Description = pageDescription detail description deprecated
                Usage = usage
                Sections =
                    section "Commands" commandEntries
                    @ argumentSection detail defaultItems
                    @ ownOptions defaultItems builtIns
                    @ groupSections detail "Options" defaultItems
                    @ globalSection
                Examples =
                    match detail with
                    | HelpDetail.Short -> []
                    | HelpDetail.Long -> examples @ defaultExamples
            }

        match resolution.Target, resolution.Rest with
        | Target.CompletionCommand, [] ->
            {
                Description = completionDescription
                Usage =
                    String.Join(
                        " ",
                        usagePrefix :: "[OPTIONS]" :: usageOf CompletionCommand.args.Items
                    )
                Sections =
                    argumentSection detail CompletionCommand.args.Items
                    @ ownOptions CompletionCommand.args.Items [ helpLine ]
                    @ installSection detail cli.Name
                Examples = []
            }
        | Target.Group(commands, GroupStop.End), [] ->
            match List.tryLast resolution.Commands with
            | Some command ->
                groupPage command.Description command.Deprecated command.Examples commands false
            | None -> groupPage cli.Description None [] commands true
        | Target.Leaf(Some command, args), [] ->
            leafPage command.Description command.Deprecated command.Examples args.Items
        | Target.Leaf(None, args), [] -> leafPage cli.Description None [] args.Items
        | _ -> invalidArg (nameof path) $"""No help page for '{String.Join(" ", path)}'"""

    let private minimumDescriptionWidth = 24

    let private stackedIndent = 8

    let internal wrap (width: int) (text: string) : string list =
        text.Split '\n'
        |> List.ofArray
        |> List.collect (fun line ->
            let words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries) |> List.ofArray

            match words with
            | [] -> [ "" ]
            // A line that fits keeps its spaces: it can be a row of a table.
            | _ when line.Length <= width -> [ line ]
            | first :: others ->
                let indent =
                    String(' ', min (line.Length - line.TrimStart(' ').Length) (max 0 (width - 1)))

                let lines, current =
                    others
                    |> List.fold
                        (fun (lines, current: string) word ->
                            if current.Length + 1 + word.Length > width then
                                current :: lines, indent + word
                            else
                                lines, current + " " + word
                        )
                        ([], indent + first)

                List.rev (current :: lines)
        )

    /// <summary>
    /// Writes a help page as text with a style.
    ///
    /// When <c>width</c> has a value, descriptions wrap to that number of columns.
    /// </summary>
    /// <param name="style">The style that decorates the text.</param>
    /// <param name="width">The number of columns, or <c>None</c> to not wrap.</param>
    /// <param name="page">The help page.</param>
    let renderWith (style: TextStyle) (width: int option) (page: HelpPage) : string =
        let renderSection (helpSection: HelpSection) =
            let labelWidth =
                helpSection.Groups
                |> List.concat
                |> List.map (fun item -> item.Label.Length)
                |> List.max

            let descriptionColumn = 2 + labelWidth + 2

            // When the labels leave too little room, each description goes under its label.
            let stacked =
                match width with
                | Some width when helpSection.Wrap ->
                    width - descriptionColumn < minimumDescriptionWidth
                | _ -> false

            let indented column (line: string) =
                if line = "" then
                    ""
                else
                    String(' ', column) + line

            let entryLines (item: HelpEntry) =
                let label = "  " + style.Label item.Label

                let descriptionLines =
                    match width with
                    | Some width when stacked ->
                        wrap (max 1 (width - stackedIndent)) item.Description
                    | Some width when helpSection.Wrap ->
                        wrap (width - descriptionColumn) item.Description
                    | _ -> item.Description.Split '\n' |> List.ofArray

                match descriptionLines with
                | _ when String.IsNullOrEmpty item.Description -> [ label ]
                | [] -> [ label ]
                | lines when stacked -> label :: (lines |> List.map (indented stackedIndent))
                | first :: others ->
                    (label + String(' ', labelWidth - item.Label.Length + 2) + first)
                    :: (others |> List.map (indented descriptionColumn))

            String.Join(
                "\n",
                style.Heading(helpSection.Heading + ":")
                :: (helpSection.Groups
                    |> List.map (List.collect entryLines)
                    |> List.reduce (fun first second -> first @ "" :: second))
            )

        let paragraph (text: string) =
            match width with
            | Some width -> String.Join("\n", wrap width text)
            | None -> text

        let usage =
            let indent = "Usage: ".Length

            let lines =
                match width with
                | Some width -> wrap (max 1 (width - indent)) page.Usage
                | None -> page.Usage.Split '\n' |> List.ofArray

            style.Heading "Usage:" + " " + String.Join("\n" + String(' ', indent), lines)

        let blocks =
            [
                if not (String.IsNullOrEmpty page.Description) then
                    paragraph page.Description
                usage
                yield!
                    page.Sections
                    |> List.filter (fun helpSection ->
                        helpSection.Groups |> List.exists (List.isEmpty >> not)
                    )
                    |> List.map renderSection
                match page.Examples with
                | [] -> ()
                | examples ->
                    String.Join(
                        "\n",
                        style.Heading "Examples:"
                        :: (examples |> List.map (fun example -> "  " + example))
                    )
            ]

        String.Join("\n\n", blocks)

    /// <summary>
    /// Writes a help page as plain text, without wrapping.
    /// </summary>
    /// <param name="page">The help page.</param>
    let render (page: HelpPage) : string = renderWith TextStyle.plain None page
