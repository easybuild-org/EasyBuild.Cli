module EasyBuild.Cli.Tests.Verify

open EasyBuild.Cli
open Scriptorium.Nib.Assertion
open type Scriptorium.Quill.Test

let command name (args: Args<unit>) = Command.create name args

let withCommands commands =
    Cli.create "my-app" |> Cli.withCommands commands

let kinds (cli: Cli<'Globals, 'T>) = Cli.verify cli |> List.map _.Kind

let flag long =
    Flag.create long |> Flag.bool |> Args.map ignore

let both (first: Args<unit>) (second: Args<unit>) =
    Args.map2 (fun () () -> ()) first second

let tests =
    testList (
        "Verify",
        [
            test (
                "a valid CLI has no problems",
                fun _ -> assertThat (Cli.verify Help.cli) (isEqualTo [])
            )

            test (
                "an option defined twice in a command is reported with its path",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                Command.group
                                    "test"
                                    [
                                        command
                                            "javascript"
                                            (both (flag "--watch") (flag "--watch"))
                                    ]
                            ]

                    assertThat
                        (Cli.verify cli)
                        (isEqualTo
                            [
                                {
                                    Path =
                                        [
                                            "test"
                                            "javascript"
                                        ]
                                    Kind = CliProblemKind.DuplicateOption "--watch"
                                }
                            ])
            )

            test (
                "a command option that repeats a global option is reported",
                fun _ ->
                    let cli =
                        withCommands [ command "build" (flag "--verbose") ]
                        |> Cli.withGlobals (flag "--verbose")

                    assertThat
                        (kinds cli)
                        (isEqualTo [ CliProblemKind.DuplicateOption "--verbose" ])
            )

            test (
                "a short name used twice is reported",
                fun _ ->
                    let short long character =
                        Flag.create long |> Flag.withShort character |> Flag.bool |> Args.map ignore

                    let cli =
                        withCommands
                            [ command "build" (both (short "--watch" 'w') (short "--write" 'w')) ]

                    assertThat (kinds cli) (isEqualTo [ CliProblemKind.DuplicateShortOption 'w' ])
            )

            test (
                "an option that takes a built-in name is reported",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                command "build" (flag "--help")
                                command
                                    "test"
                                    (Flag.create "--hidden"
                                     |> Flag.withShort 'h'
                                     |> Flag.bool
                                     |> Args.map ignore)
                            ]

                    assertThat
                        (kinds cli)
                        (isEqualTo
                            [
                                CliProblemKind.ReservedOption "--help"
                                CliProblemKind.ReservedOption "-h"
                            ])
            )

            test (
                "a global --version is reserved when the CLI has a version",
                fun _ ->
                    let cli =
                        withCommands [ command "build" (Args.succeed ()) ]
                        |> Cli.withVersion "1.0.0"
                        |> Cli.withGlobals (flag "--version")

                    assertThat (kinds cli) (isEqualTo [ CliProblemKind.ReservedOption "--version" ])
            )

            test (
                "an option name must start with -- and a short name cannot be -",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                command
                                    "build"
                                    (both
                                        (flag "watch")
                                        (Flag.create "--dash"
                                         |> Flag.withShort '-'
                                         |> Flag.bool
                                         |> Args.map ignore))
                            ]

                    assertThat
                        (kinds cli)
                        (isEqualTo
                            [
                                CliProblemKind.InvalidOptionName "watch"
                                CliProblemKind.InvalidOptionName "--"
                            ])
            )

            test (
                "a required argument after an optional one is reported",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                command
                                    "copy"
                                    (both
                                        (Argument.create "<SOURCE>" Value.file
                                         |> Argument.optional
                                         |> Args.map ignore)
                                        (Argument.create "<TARGET>" Value.file
                                         |> Argument.required
                                         |> Args.map ignore))
                            ]

                    assertThat
                        (kinds cli)
                        (isEqualTo [ CliProblemKind.RequiredAfterOptional "<TARGET>" ])
            )

            test (
                "a repeatable argument or a rest that is not last is reported",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                command
                                    "copy"
                                    (both
                                        (Argument.create "<SOURCES>" Value.file
                                         |> Argument.many
                                         |> Args.map ignore)
                                        (Argument.create "<TARGET>" Value.file
                                         |> Argument.optional
                                         |> Args.map ignore))
                                command
                                    "run"
                                    (both
                                        (Args.rest "<ARGUMENTS>" |> Args.map ignore)
                                        (Argument.create "<SCRIPT>" Value.file
                                         |> Argument.optional
                                         |> Args.map ignore))
                            ]

                    assertThat
                        (kinds cli)
                        (isEqualTo
                            [
                                CliProblemKind.NotLast "<SOURCES>"
                                CliProblemKind.NotLast "<ARGUMENTS>"
                            ])
            )

            test (
                "global options cannot have positional arguments",
                fun _ ->
                    let cli =
                        withCommands [ command "build" (Args.succeed ()) ]
                        |> Cli.withGlobals (
                            Argument.create "<FILE>" Value.file |> Argument.optional
                        )

                    assertThat (kinds cli) (isEqualTo [ CliProblemKind.GlobalArgument "<FILE>" ])
            )

            test (
                "a command name or alias used twice in a group is reported",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                command "build" (Args.succeed ()) |> Command.withAlias "b"
                                command "bundle" (Args.succeed ()) |> Command.withAlias "b"
                            ]

                    assertThat (kinds cli) (isEqualTo [ CliProblemKind.DuplicateCommand "b" ])
            )

            test (
                "completion and __complete are reserved at the root only",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                command "completion" (Args.succeed ())
                                command "build" (Args.succeed ()) |> Command.withAlias "__complete"
                                Command.group "shell" [ command "completion" (Args.succeed ()) ]
                            ]

                    assertThat
                        (kinds cli)
                        (isEqualTo
                            [
                                CliProblemKind.ReservedCommand "completion"
                                CliProblemKind.ReservedCommand "__complete"
                            ])
            )

            test (
                "a group needs commands and at most one default",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                Command.group "empty" []
                                Command.group
                                    "test"
                                    [
                                        command "javascript" (Args.succeed ()) |> Command.asDefault
                                        command "dotnet" (Args.succeed ()) |> Command.asDefault
                                    ]
                            ]

                    assertThat
                        (Cli.verify cli)
                        (isEqualTo
                            [
                                {
                                    Path = [ "empty" ]
                                    Kind = CliProblemKind.EmptyGroup
                                }
                                {
                                    Path = [ "test" ]
                                    Kind =
                                        CliProblemKind.MultipleDefaultCommands
                                            [
                                                "javascript"
                                                "dotnet"
                                            ]
                                }
                            ])
            )

            test (
                "a problem message names the command path",
                fun _ ->
                    assertThat
                        (CliProblem.message
                            "my-app"
                            {
                                Path =
                                    [
                                        "test"
                                        "javascript"
                                    ]
                                Kind = CliProblemKind.DuplicateOption "--watch"
                            })
                        (isEqualTo
                            "my-app test javascript: option --watch is defined more than once")
            )

            test (
                "a between with a minimum larger than its maximum is reported",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                both
                                    (CliOption.create "--jobs" (Value.between 10 1 Value.int)
                                     |> CliOption.optional
                                     |> Args.map ignore)
                                    (Argument.create
                                        "<COUNT>"
                                        (Value.list ',' (Value.between 5 2 Value.int))
                                     |> Argument.optional
                                     |> Args.map ignore)
                                |> command "build"
                            ]

                    assertThat
                        (Cli.verify cli |> List.map (CliProblem.message "my-app"))
                        (isEqualTo
                            [
                                "my-app build: --jobs: the minimum 10 is larger than the maximum 1"
                                "my-app build: <COUNT>: the minimum 5 is larger than the maximum 2"
                            ])
            )

            test (
                "a flag defaulting to true without negation is reported",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                command
                                    "build"
                                    (Flag.create "--color" |> Flag.defaultTo true |> Args.map ignore)
                            ]

                    assertThat
                        (Cli.verify cli)
                        (isEqualTo
                            [
                                {
                                    Path = [ "build" ]
                                    Kind = CliProblemKind.UnnegatableDefaultTrue "--color"
                                }
                            ])

                    assertThat
                        (Cli.verify cli |> List.map (CliProblem.message "my-app"))
                        (isEqualTo
                            [
                                "my-app build: flag --color defaults to true without Flag.withNegation, so the user cannot turn it off"
                            ])
            )

            test (
                "a negatable flag defaulting to true passes verify",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                command
                                    "build"
                                    (Flag.create "--color"
                                     |> Flag.withNegation
                                     |> Flag.defaultTo true
                                     |> Args.map ignore)
                            ]

                    assertThat (Cli.verify cli) (isEqualTo [])
            )

            test (
                "a flag defaulting to false without negation passes verify",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                command
                                    "build"
                                    (Flag.create "--color"
                                     |> Flag.defaultTo false
                                     |> Args.map ignore)
                            ]

                    assertThat (Cli.verify cli) (isEqualTo [])
            )

            test (
                "an option whose default value is on passes verify",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                command
                                    "build"
                                    (CliOption.create "--mode" Value.string
                                     |> CliOption.defaultTo "on"
                                     |> Args.map ignore)
                            ]

                    assertThat (Cli.verify cli) (isEqualTo [])
            )

            test (
                "a flag defaulting to true with an environment variable or a configuration key passes verify",
                fun _ ->
                    let cli =
                        withCommands
                            [
                                command
                                    "build"
                                    (both
                                        (Flag.create "--color"
                                         |> Flag.withEnvironmentVariable "MY_APP_COLOR"
                                         |> Flag.defaultTo true
                                         |> Args.map ignore)
                                        (Flag.create "--cache"
                                         |> Flag.withConfigurationKey "cache"
                                         |> Flag.defaultTo true
                                         |> Args.map ignore))
                            ]

                    assertThat (Cli.verify cli) (isEqualTo [])
            )

            test (
                "a global flag defaulting to true without negation is reported once",
                fun _ ->
                    let cli =
                        withCommands [ command "build" (flag "--watch") ]
                        |> Cli.withGlobals (
                            Flag.create "--color" |> Flag.defaultTo true |> Args.map ignore
                        )

                    assertThat
                        (kinds cli)
                        (isEqualTo [ CliProblemKind.UnnegatableDefaultTrue "--color" ])
            )
        ]
    )
