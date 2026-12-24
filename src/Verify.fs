module internal EasyBuild.Cli.Verify

open System
open EasyBuild.Cli.Advanced

let cli (cli: Cli<'Globals, 'Command>) : CliProblem list =
    let problems = ResizeArray<CliProblem>()

    let report path kind =
        problems.Add
            {
                Path = path
                Kind = kind
            }

    let duplicates (values: 'Value list) =
        values
        |> List.countBy id
        |> List.filter (fun (_, count) -> count > 1)
        |> List.map fst

    let globalOptions = Item.options cli.Globals.Items

    let checkNames
        path
        (ownOptions: OptionMetadata list)
        (inherited: OptionMetadata list)
        namesCommand
        =
        let reserved =
            BuiltIn.options cli.Version.IsSome namesCommand |> List.map BuiltIn.optionName

        let all = inherited @ ownOptions
        let names = List.collect OptionMetadata.names
        // The check of the global options already reports these.
        let inheritedLongs = inherited |> names |> duplicates
        let inheritedShorts = inherited |> List.choose _.Short |> duplicates

        for name in all |> names |> duplicates |> List.except inheritedLongs do
            report path (CliProblemKind.DuplicateOption name)

        for short in all |> List.choose _.Short |> duplicates |> List.except inheritedShorts do
            report path (CliProblemKind.DuplicateShortOption short)

        let inheritedNames = names inherited

        for metadata in all do
            for other in all do
                let isOwn =
                    not (
                        List.contains metadata.Long inheritedNames
                        && List.contains other.Long inheritedNames
                    )

                if isOwn && other.Negatable then
                    for name in OptionMetadata.names metadata do
                        for otherName in OptionMetadata.names other do
                            if name = OptionMetadata.negation otherName then
                                report path (CliProblemKind.UnreachableOption(name, otherName))

        for metadata in ownOptions do
            for name in OptionMetadata.names metadata do
                if
                    not (name.StartsWith("--", System.StringComparison.Ordinal))
                    || name.Length < 3
                    || name.Contains "="
                    || name.Contains " "
                then
                    report path (CliProblemKind.InvalidOptionName name)

                if List.contains name reserved then
                    report path (CliProblemKind.ReservedOption name)

            if metadata.Short = Some '-' then
                report path (CliProblemKind.InvalidOptionName "--")

            if metadata.Short = Some BuiltIn.shortHelp then
                report path (CliProblemKind.ReservedOption "-h")

            if
                metadata.DefaultState = Some true
                && not metadata.Negatable
                && metadata.EnvironmentVariable.IsNone
                && metadata.ConfigurationKey.IsNone
            then
                report path (CliProblemKind.UnnegatableDefaultTrue metadata.Long)

            for mistake in metadata.ValueMistakes |> List.distinct do
                report path (CliProblemKind.InvalidValue(metadata.Long, mistake))

            match metadata.ImplicitValue with
            | Some implicitValue when
                not metadata.Choices.IsEmpty
                && not (List.contains implicitValue metadata.Choices)
                ->
                let keys = String.concat ", " metadata.Choices

                report
                    path
                    (CliProblemKind.InvalidValue(
                        metadata.Long,
                        $"implicit value: '{implicitValue}' is not one of: {keys}"
                    ))
            | _ -> ()

            if metadata.ImplicitValue.IsSome && metadata.RestName.IsSome then
                report
                    path
                    (CliProblemKind.InvalidValue(
                        metadata.Long,
                        "a rest option cannot have an implicit value"
                    ))

    let checkPositionals path (items: Item list) =
        let positionals =
            Item.flatten items
            |> List.filter (
                function
                | Item.Argument _
                | Item.Rest _ -> true
                | _ -> false
            )

        let rec checkLast (positionals: Item list) =
            match positionals with
            | []
            | [ _ ] -> ()
            | Item.Argument metadata :: rest ->
                if metadata.Repeatable then
                    report path (CliProblemKind.NotLast metadata.Name)

                checkLast rest
            | Item.Rest name :: rest ->
                report path (CliProblemKind.NotLast name)
                checkLast rest
            | _ :: rest -> checkLast rest

        checkLast positionals

        // Positional values are given in order, so a required argument after an optional one can never be reached alone.
        let rec checkOrder (seenOptional: bool) (items: Item list) : bool =
            items
            |> List.fold
                (fun seenOptional item ->
                    match item with
                    | Item.Argument metadata ->
                        if metadata.Required && seenOptional then
                            report path (CliProblemKind.RequiredAfterOptional metadata.Name)

                        seenOptional || not metadata.Required || metadata.Repeatable
                    | Item.Section(_, children) -> checkOrder seenOptional children
                    // The user can omit the whole group.
                    | Item.AllOrNone children ->
                        let seenOptional = checkOrder seenOptional children
                        seenOptional || not (Item.arguments children).IsEmpty
                    | Item.Exclusive alternatives ->
                        alternatives
                        |> List.fold
                            (fun seenOptional alternative ->
                                let seenOptional = checkOrder seenOptional alternative
                                seenOptional || not (Item.arguments alternative).IsEmpty
                            )
                            seenOptional
                    | Item.Option _
                    | Item.Rest _ -> seenOptional
                )
                seenOptional

        checkOrder false items |> ignore

        let positionalNames = positionals |> List.choose Item.key

        for name in positionalNames |> List.distinct do
            if String.IsNullOrWhiteSpace name then
                report path (CliProblemKind.InvalidArgumentName name)

        for name in duplicates positionalNames do
            if not (String.IsNullOrWhiteSpace name) then
                report path (CliProblemKind.DuplicateArgument name)

    let checkLeaf path (items: Item list) namesCommand =
        checkNames path (Item.options items) globalOptions namesCommand
        checkPositionals path items

        for argument in Item.arguments items do
            for mistake in argument.ValueMistakes |> List.distinct do
                report path (CliProblemKind.InvalidValue(argument.Name, mistake))

    let rec checkGroup path (commands: Command<'Command> list) =
        let names =
            commands |> List.collect (fun command -> command.Name :: command.Aliases)

        for name in names do
            if
                String.IsNullOrWhiteSpace name
                || name.StartsWith("-", System.StringComparison.Ordinal)
                || name.Contains " "
            then
                report path (CliProblemKind.InvalidCommandName name)

        for name in duplicates names do
            report path (CliProblemKind.DuplicateCommand name)

        match commands |> List.filter _.IsDefault with
        | _ :: _ :: _ as defaults ->
            report path (CliProblemKind.MultipleDefaultCommands(defaults |> List.map _.Name))
        | _ -> ()

        if List.isEmpty path then
            for name in names do
                if
                    name = BuiltIn.completeCommand
                    || (BuiltIn.tryRootCommand cli.HelpCommand name).IsSome
                then
                    report path (CliProblemKind.ReservedCommand name)

        for command in commands do
            let commandPath = path @ [ command.Name ]

            match command.Node with
            | Node.Leaf args -> checkLeaf commandPath args.Items true
            | Node.Group [] -> report commandPath CliProblemKind.EmptyGroup
            | Node.Group children -> checkGroup commandPath children

    if String.IsNullOrWhiteSpace cli.Name then
        report [] (CliProblemKind.InvalidCliName cli.Name)

    checkNames [] globalOptions [] false

    for argument in Item.arguments cli.Globals.Items do
        report [] (CliProblemKind.GlobalArgument argument.Name)

    match Item.rest cli.Globals.Items with
    | Some name -> report [] (CliProblemKind.GlobalArgument name)
    | None -> ()

    match cli.Root with
    | Node.Group commands -> checkGroup [] commands
    | Node.Leaf args -> checkLeaf [] args.Items false

    List.ofSeq problems
