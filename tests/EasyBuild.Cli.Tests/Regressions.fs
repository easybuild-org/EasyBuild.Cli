module EasyBuild.Cli.Tests.Regressions

open EasyBuild.Cli
open EasyBuild.Cli.Advanced
open Scriptorium.Nib.Assertion
open EasyBuild.Cli.Tests.Snapshots
open type Scriptorium.Quill.Test

type Tool =
    | Build of target: string
    | Test

let output =
    CliOption.create "--output" Value.directory
    |> CliOption.withShort 'o'
    |> CliOption.optional

let globals =
    args {
        let! verbose = Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.count
        and! output = output
        return verbose, output
    }

let cli =
    Cli.create "app"
    |> Cli.withVersion "2.0.0"
    |> Cli.withCommands
        [
            Command.group
                "tools"
                [
                    Argument.create "<TARGET>" Value.string
                    |> Argument.optional
                    |> Args.map (fun target -> Build(defaultArg target "all"))
                    |> Command.create "build"

                    |> Command.asDefault

                    Command.create "test" (Args.succeed Test)
                ]
        ]
    |> Cli.withGlobals globals

let compiler =
    Cli.create "compiler"
    |> Cli.withVersion "1.0.0"
    |> Cli.withCommands
        [
            args {
                let! _ =
                    Argument.create "<PROJECT>" Value.file
                    |> Argument.withHelp "Project file"
                    |> Argument.optional

                and! _ =
                    CliOption.create
                        "--lang"
                        (Value.choice
                            [
                                "js", "js"
                                "py", "py"
                            ])
                    |> CliOption.withHelp "Language"

                and! _ = Flag.create "--watch"
                return ()
            }
            |> Command.create "compile"
            |> Command.withHelp "Compile the project"
            |> Command.withExample "compiler src --lang py"
            |> Command.asDefault

            Command.create "clean" (Args.succeed ()) |> Command.withHelp "Delete the output"
        ]
    |> Cli.withGlobals (Flag.create "--verbose" |> Flag.bool)

let runner =
    Cli.create "runner"
    |> Cli.withVersion "1.0.0"
    |> Cli.withArgs (
        args {
            let! project = Argument.create "<PROJECT>" Value.string |> Argument.optional

            and! run =
                CliOption.create "--run" (Value.string |> Value.withPlaceholder "<COMMAND>")
                |> CliOption.withShort 'r'
                |> CliOption.withHelp "Run a command"
                |> CliOption.rest

            and! script =
                Flag.create "--script"
                |> Flag.withShort 's'
                |> Flag.withNegation
                |> Flag.rest "<ARGS>"

            and! verbose = Flag.create "--verbose" |> Flag.withShort 'v'
            return project, run, script, verbose
        }
    )

let aliased =
    Cli.create "aliased"
    |> Cli.withArgs (
        args {
            let! language =
                CliOption.create
                    "--lang"
                    (Value.choice
                        [
                            "js", "js"
                            "py", "py"
                        ])
                |> CliOption.withAlias "--language"

            and! color =
                Flag.create "--color"
                |> Flag.withAlias "--colour"
                |> Flag.withNegation
                |> Flag.defaultTo true

            and! run =
                CliOption.create "--run" Value.string
                |> CliOption.withAlias "--execute"
                |> CliOption.rest

            return language, color, run
        }
    )

let helpCommandOff =
    Cli.create "app"
    |> Cli.withCommands
        [
            Argument.create "<TARGET>" Value.string
            |> Argument.optional
            |> Args.map (Option.defaultValue "all")
            |> Command.create "build"
            |> Command.asDefault

            Command.group
                "test"
                [
                    Command.create "javascript" (Args.succeed "javascript")
                    |> Command.withAlias "js"
                ]

            Command.create "secret" (Args.succeed "secret") |> Command.hidden
        ]

let helpCommandOn =
    helpCommandOff
    |> Cli.withHelpCommand
    |> Cli.withGlobals (Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.bool)

let noEnvironment (_: string) : string option = None

let parsed arguments =
    match Cli.parse noEnvironment arguments cli with
    | Ok(CliResult.Parsed(globals, command, _)) -> globals, command
    | other -> failwith $"expected a parsed command but got %A{other}"

let kinds arguments =
    match Cli.parse noEnvironment arguments cli with
    | Error errors -> errors |> List.map _.Kind
    | other -> failwith $"expected errors but got %A{other}"

let labels words =
    (Completion.complete cli words).Candidates |> List.map _.Label

let flagCli =
    Cli.create "flags"
    |> Cli.withArgs (
        Args.map2
            (fun dry level -> dry, level)
            (Flag.create "--dry-run" |> Flag.bool)
            (Flag.create "--level" |> Flag.withEnvironmentVariable "LEVEL" |> Flag.count)
    )

let elevenFlags =
    args {
        let! flag1 = Flag.create "--flag1"
        and! flag2 = Flag.create "--flag2"
        and! flag3 = Flag.create "--flag3"
        and! flag4 = Flag.create "--flag4"
        and! flag5 = Flag.create "--flag5"
        and! flag6 = Flag.create "--flag6"
        and! flag7 = Flag.create "--flag7"
        and! flag8 = Flag.create "--flag8"
        and! flag9 = Flag.create "--flag9"
        and! flag10 = Flag.create "--flag10"
        and! flag11 = Flag.create "--flag11"

        return
            [
                flag1
                flag2
                flag3
                flag4
                flag5
                flag6
                flag7
                flag8
                flag9
                flag10
                flag11
            ]
    }

let errorKinds (result: Result<'Value, CliError list>) =
    match result with
    | Ok _ -> []
    | Error errors -> errors |> List.map _.Kind

let tests =
    testList (
        "Regressions",
        [
            test (
                "a command line of 100 000 tokens does not overflow the stack",
                fun _ ->
                    let count = 100_000
                    let shortFlags = List.replicate count "-v"
                    let longFlags = List.replicate count "--verbose"

                    let optionValues =
                        List.replicate
                            (count / 2)
                            [
                                "-o"
                                "out"
                            ]
                        |> List.concat

                    assertThat
                        (parsed (
                            [
                                "tools"
                                "build"
                            ]
                            @ shortFlags
                        ))
                        (isEqualTo ((count, None), Build "all"))

                    assertThat
                        (parsed (
                            longFlags
                            @ [
                                "tools"
                                "test"
                            ]
                        ))
                        (isEqualTo ((count, None), Test))

                    assertThat
                        (kinds (
                            optionValues
                            @ [
                                "tools"
                                "test"
                            ]
                         )
                         |> List.distinct)
                        (isEqualTo [ CliErrorKind.RepeatedOption "--output" ])

                    assertThat
                        (kinds (
                            [
                                "tools"
                                "build"
                                "all"
                            ]
                            @ List.replicate count "extra"
                        ))
                            .Length
                        (isEqualTo count)

                    assertThat
                        (labels (
                            shortFlags
                            @ [
                                "tools"
                                ""
                            ]
                        ))
                        (isEqualTo
                            [
                                "build"
                                "test"
                            ])
            )

            test (
                "help marks the default command",
                fun context ->
                    snapshot context (Help.page cli HelpDetail.Short [ "tools" ] |> Help.render)
            )

            test (
                "a global option before a subcommand does not select the default command",
                fun _ ->
                    assertThat
                        (parsed
                            [
                                "tools"
                                "--verbose"
                                "test"
                            ])
                        (isEqualTo ((1, None), Test))

                    assertThat
                        (parsed
                            [
                                "tools"
                                "-v"
                                "-o"
                                "out"
                                "test"
                            ])
                        (isEqualTo ((1, Some "out"), Test))

                    assertThat
                        (parsed
                            [
                                "tools"
                                "--verbose"
                            ])
                        (isEqualTo ((1, None), Build "all"))

                    assertThat
                        (Report.commandPath
                            cli
                            [
                                "tools"
                                "--verbose"
                                "test"
                            ])
                        (isEqualTo
                            [
                                "tools"
                                "test"
                            ])
            )

            test (
                "a short bundle that ends with an option taking a value is a global option",
                fun _ ->
                    assertThat
                        (parsed
                            [
                                "-vo"
                                "out"
                                "tools"
                                "test"
                            ])
                        (isEqualTo ((1, Some "out"), Test))

                    assertThat
                        (labels
                            [
                                "-vo"
                                ""
                            ])
                        (isEqualTo [])

                    assertThat
                        (Report.commandPath
                            cli
                            [
                                "-vo"
                                "out"
                                "tools"
                                "test"
                            ])
                        (isEqualTo
                            [
                                "tools"
                                "test"
                            ])
            )

            test (
                "an args block with 11 values parses under Native AOT",
                fun _ ->
                    let flags = Cli.create "flags" |> Cli.withArgs elevenFlags

                    match
                        Cli.parse
                            noEnvironment
                            [
                                "--flag1"
                                "--flag6"
                                "--flag11"
                            ]
                            flags
                    with
                    | Ok(CliResult.Parsed((), values, _)) ->
                        assertThat
                            values
                            (isEqualTo
                                [
                                    true
                                    false
                                    false
                                    false
                                    false
                                    true
                                    false
                                    false
                                    false
                                    false
                                    true
                                ])
                    | other -> failwith $"expected parsed values but got %A{other}"
            )

            test (
                "a flag given a value is an error",
                fun _ ->
                    match Cli.parse noEnvironment [ "--dry-run=false" ] flagCli with
                    | Error errors ->
                        assertThat
                            (errors |> List.map _.Kind)
                            (isEqualTo [ CliErrorKind.UnexpectedValue "--dry-run" ])
                    | other -> failwith $"expected an error but got %A{other}"
            )

            test (
                "a counted flag reads a number from its environment variable",
                fun _ ->
                    let environment name =
                        if name = "LEVEL" then
                            Some "3"
                        else
                            None

                    assertThat
                        (Cli.parse environment [] flagCli)
                        (isEqualTo (Ok(CliResult.Parsed((), (false, 3), []))))

                    let zero name =
                        if name = "LEVEL" then
                            Some "0"
                        else
                            None

                    assertThat
                        (Cli.parse zero [] flagCli)
                        (isEqualTo (Ok(CliResult.Parsed((), (false, 0), []))))
            )

            test (
                "a choice default that is not a choice does not throw",
                fun _ ->
                    let args =
                        CliOption.create
                            "--mode"
                            (Value.choice
                                [
                                    "fast", 1
                                    "slow", 2
                                ])
                        |> CliOption.defaultTo 3

                    assertThat
                        (Item.options args.Items |> List.map _.DefaultText)
                        (isEqualTo [ Some "3" ])
            )

            test (
                "--version and completion are accepted after global options",
                fun _ ->
                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "-v"
                                "--version"
                            ]
                            cli)
                        (isEqualTo (Ok(CliResult.ShowVersion "2.0.0")))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "-v"
                                "completion"
                                "bash"
                            ]
                            cli)
                        (isEqualTo (Ok(CliResult.ShowCompletionScript(Shell.Bash, "app"))))
            )

            test (
                "-h given as the value of an option is a value, not help",
                fun _ ->
                    assertThat
                        (parsed
                            [
                                "-o"
                                "-h"
                                "tools"
                                "test"
                            ])
                        (isEqualTo ((0, Some "-h"), Test))
            )

            test (
                "-- where a command is expected runs the default command or reports a missing command",
                fun _ ->
                    assertThat
                        (parsed
                            [
                                "tools"
                                "--"
                                "x"
                            ])
                        (isEqualTo ((0, None), Build "x"))

                    assertThat
                        (kinds
                            [
                                "--"
                                "tools"
                            ])
                        (isEqualTo [ CliErrorKind.MissingCommand ])
            )

            test (
                "a missing value is not also reported as a missing required option",
                fun _ ->
                    let required =
                        Cli.create "r"
                        |> Cli.withArgs (
                            CliOption.create "--env" Value.string
                            |> CliOption.withShort 'e'
                            |> CliOption.withEnvironmentVariable "APP_ENV"
                            |> CliOption.required
                        )

                    let kinds arguments =
                        match Cli.parse noEnvironment arguments required with
                        | Error errors -> errors |> List.map _.Kind
                        | other -> failwith $"expected errors but got %A{other}"

                    assertThat
                        (kinds [ "-e" ])
                        (isEqualTo [ CliErrorKind.MissingOptionValue("-e", "<VALUE>") ])

                    assertThat
                        (kinds
                            [
                                "--enw"
                                "x"
                            ])
                        (isEqualTo [ CliErrorKind.UnknownOption("--enw", Some "--env") ])

                    assertThat
                        (kinds [])
                        (isEqualTo
                            [
                                CliErrorKind.MissingRequiredOption(
                                    "--env",
                                    "<VALUE>",
                                    Some "APP_ENV",
                                    None
                                )
                            ])
            )

            test (
                "a conflict and a repeat point at the option name",
                fun _ ->
                    let exclusive =
                        Cli.create "x"
                        |> Cli.withArgs (
                            Args.oneOf
                                [
                                    CliOption.create "--canary" Value.int
                                    |> CliOption.required
                                    |> Args.map ignore
                                    Flag.create "--blue-green" |> Flag.bool |> Args.map ignore
                                ]
                        )

                    let sources arguments =
                        match Cli.parse noEnvironment arguments exclusive with
                        | Error errors -> errors |> List.map _.Source
                        | other -> failwith $"expected errors but got %A{other}"

                    assertThat
                        (sources
                            [
                                "--canary"
                                "10"
                                "--blue-green"
                            ])
                        (isEqualTo [ Some(Source.CommandLine 2) ])

                    assertThat
                        (sources
                            [
                                "--canary"
                                "1"
                                "--canary"
                                "2"
                            ])
                        (isEqualTo [ Some(Source.CommandLine 2) ])
            )

            test (
                "completion ignores options after -- and completes --option=value",
                fun _ ->
                    let build =
                        Cli.create "b"
                        |> Cli.withCommands
                            [
                                args {
                                    let! format =
                                        CliOption.create
                                            "--format"
                                            (Value.choice
                                                [
                                                    "json", "json"
                                                    "text", "text"
                                                ])
                                        |> CliOption.optional

                                    and! files =
                                        Argument.create "<FILES>" Value.string |> Argument.many

                                    return format, files
                                }
                                |> Command.create "build"
                            ]

                    let labels words =
                        (Completion.complete build words).Candidates |> List.map _.Label

                    assertThat
                        (labels
                            [
                                "build"
                                "--"
                                "-"
                            ])
                        (isEqualTo [])

                    assertThat
                        (labels
                            [
                                "build"
                                "--format=j"
                            ])
                        (isEqualTo [ "--format=json" ])
            )

            test (
                "completion offers the values of a global option before the command",
                fun _ ->
                    let result =
                        Completion.complete
                            cli
                            [
                                "-o"
                                ""
                            ]

                    assertThat result.Directive (isEqualTo CompletionDirective.Directories)
            )

            test (
                "verify reports a global rest, duplicate arguments and an unreachable negation",
                fun _ ->
                    let broken =
                        Cli.create "broken"
                        |> Cli.withCommands
                            [
                                Command.create
                                    "copy"
                                    (args {
                                        let! _ =
                                            Argument.create "<FILE>" Value.file |> Argument.required

                                        and! _ =
                                            Argument.create "<FILE>" Value.file |> Argument.required

                                        and! _ =
                                            Flag.create "--color" |> Flag.withNegation |> Flag.bool

                                        and! _ = Flag.create "--no-color" |> Flag.bool
                                        return ()
                                    })
                            ]
                        |> Cli.withGlobals (Args.rest "<EXTRA>")

                    assertThat
                        (Cli.verify broken |> List.map _.Kind)
                        (isEqualTo
                            [
                                CliProblemKind.GlobalArgument "<EXTRA>"
                                CliProblemKind.UnreachableOption("--no-color", "--color")
                                CliProblemKind.DuplicateArgument "<FILE>"
                            ])
            )

            test (
                "help marks required options and lists them in the usage",
                fun _ ->
                    let required =
                        Cli.create "r"
                        |> Cli.withArgs (
                            CliOption.create "--name" Value.string
                            |> CliOption.withHelp "Your name"
                            |> CliOption.required
                        )

                    let page = Help.page required HelpDetail.Short []
                    assertThat page.Usage (isEqualTo "r [OPTIONS] --name <VALUE>")

                    assertThat
                        (page.Sections
                         |> List.collect (_.Groups >> List.concat)
                         |> List.map _.Description
                         |> List.head)
                        (isEqualTo "Your name [required]")
            )

            test (
                "the help of a CLI with a default command shows how to use that command",
                fun context ->
                    snapshot context (Help.page compiler HelpDetail.Long [] |> Help.render)
            )

            test (
                "the usage lines of a default command wrap one by one",
                fun context ->
                    let help =
                        Help.page compiler HelpDetail.Short []
                        |> Help.renderWith TextStyle.plain (Some 30)

                    snapshot context help
            )

            test (
                "a default group shows the usage of its own default command",
                fun context ->
                    let nested =
                        Cli.create "app"
                        |> Cli.withCommands
                            [
                                Command.group
                                    "tools"
                                    [
                                        Flag.create "--fast"
                                        |> Flag.bool
                                        |> Command.create "build"
                                        |> Command.asDefault
                                    ]
                                |> Command.asDefault
                            ]

                    snapshot context (Help.page nested HelpDetail.Short [] |> Help.render)

                    let labels =
                        (Completion.complete nested [ "--f" ]).Candidates |> List.map _.Label

                    assertThat labels (isEqualTo [ "--fast" ])
            )

            test (
                "completion offers the paths of the default command next to the commands",
                fun _ ->
                    let all = Completion.complete compiler [ "" ]

                    assertThat
                        (all.Candidates |> List.map _.Label)
                        (isEqualTo
                            [
                                "compile"
                                "clean"
                                "completion"
                            ])

                    assertThat all.Directive (isEqualTo CompletionDirective.Files)

                    let prefixed =
                        Completion.complete
                            compiler
                            [
                                "--verbose"
                                "cl"
                            ]

                    assertThat (prefixed.Candidates |> List.map _.Label) (isEqualTo [ "clean" ])
                    assertThat prefixed.Directive (isEqualTo CompletionDirective.Files)
            )

            test (
                "completion offers the options of the default command",
                fun _ ->
                    let labels words =
                        (Completion.complete compiler words).Candidates |> List.map _.Label

                    assertThat
                        (labels
                            [
                                "--verbose"
                                "--"
                            ])
                        (isEqualTo
                            [
                                "--lang"
                                "--watch"
                                "--help"
                                "--version"
                            ])

                    assertThat (labels [ "--lang=p" ]) (isEqualTo [ "--lang=py" ])

                    assertThat
                        (labels [ "--v" ])
                        (isEqualTo
                            [
                                "--verbose"
                                "--version"
                            ])

                    assertThat
                        (labels
                            [
                                "--watch"
                                "--v"
                            ])
                        (isEqualTo
                            [
                                "--verbose"
                                "--version"
                            ])

                    assertThat
                        (labels
                            [
                                "compile"
                                "--v"
                            ])
                        (isEqualTo [ "--verbose" ])
            )

            test (
                "--version after an option or argument of the default command shows the version",
                fun _ ->
                    let parse arguments =
                        Cli.parse noEnvironment arguments compiler

                    let kinds arguments =
                        match parse arguments with
                        | Error errors -> errors |> List.map _.Kind
                        | other -> failwith $"expected errors but got %A{other}"

                    for arguments in
                        [
                            [
                                "--watch"
                                "--version"
                            ]
                            [
                                "src"
                                "--version"
                            ]
                            [
                                "--bad"
                                "--version"
                            ]
                        ] do
                        assertThat (parse arguments) (isEqualTo (Ok(CliResult.ShowVersion "1.0.0")))

                    assertThat
                        (kinds
                            [
                                "--watch"
                                "--verson"
                            ])
                        (isEqualTo [ CliErrorKind.UnknownOption("--verson", Some "--version") ])

                    assertThat
                        (kinds
                            [
                                "compile"
                                "--version"
                            ])
                        (isEqualTo [ CliErrorKind.UnknownOption("--version", None) ])
            )

            test (
                "a default command without an argument adds no options to the commands",
                fun _ ->
                    let simple =
                        Cli.create "app"
                        |> Cli.withCommands
                            [
                                Flag.create "--fast"
                                |> Flag.bool
                                |> Command.create "build"
                                |> Command.asDefault
                            ]

                    let result = Completion.complete simple [ "" ]

                    assertThat
                        (result.Candidates |> List.map _.Label)
                        (isEqualTo
                            [
                                "build"
                                "completion"
                            ])

                    assertThat result.Directive (isEqualTo CompletionDirective.NoFiles)
            )

            test (
                "a description with paragraphs stays in its column with and without a width",
                fun context ->
                    let paragraphs =
                        Cli.create "app"
                        |> Cli.withArgs (
                            Flag.create "--fast" |> Flag.withHelp "First\n\nSecond" |> Flag.bool
                        )

                    let page = Help.page paragraphs HelpDetail.Long []

                    for width in
                        [
                            None
                            Some 80
                        ] do
                        snapshotNamed
                            context
                            (match width with
                             | Some columns -> $"width {columns}"
                             | None -> "no width")
                            (Help.renderWith TextStyle.plain width page)
            )

            test (
                "a rest option takes all the tokens after it",
                fun _ ->
                    for arguments, expected in
                        [
                            [], (None, [], None, false)
                            [
                                "src"
                                "-v"
                                "--run"
                                "node"
                                "a.js"
                                "-v"
                                "--help"
                                "--"
                                "--run"
                            ],
                            (Some "src",
                             [
                                 "node"
                                 "a.js"
                                 "-v"
                                 "--help"
                                 "--"
                                 "--run"
                             ],
                             None,
                             true)
                            [
                                "--run=node"
                                "a.js"
                                "--version"
                            ],
                            (None,
                             [
                                 "node"
                                 "a.js"
                                 "--version"
                             ],
                             None,
                             false)
                            [
                                "-vr"
                                "node"
                                "-h"
                            ],
                            (None,
                             [
                                 "node"
                                 "-h"
                             ],
                             None,
                             true)
                            [
                                "-rnode"
                                "-h"
                            ],
                            (None,
                             [
                                 "node"
                                 "-h"
                             ],
                             None,
                             false)
                            [
                                "--run"
                                "--help"
                            ],
                            (None, [ "--help" ], None, false)
                            [ "--script" ], (None, [], Some [], false)
                            [
                                "--script"
                                "-v"
                                "x"
                            ],
                            (None,
                             [],
                             Some
                                 [
                                     "-v"
                                     "x"
                                 ],
                             false)
                            [
                                "-sv"
                                "x"
                                "-h"
                            ],
                            (None,
                             [],
                             Some
                                 [
                                     "x"
                                     "-h"
                                 ],
                             true)
                            [
                                "--no-script"
                                "src"
                            ],
                            (Some "src", [], None, false)
                            [
                                "--"
                                "--run"
                            ],
                            (Some "--run", [], None, false)
                        ] do
                        assertThat
                            (Cli.parse noEnvironment arguments runner)
                            (isEqualTo (Ok(CliResult.Parsed((), expected, []))))
            )

            test (
                "a rest option needs a value, and help before it is the help of the CLI",
                fun _ ->
                    assertThat
                        (Cli.parse noEnvironment [ "--run" ] runner
                         |> Result.mapError (List.map _.Kind))
                        (isEqualTo (Error [ CliErrorKind.MissingOptionValue("--run", "<COMMAND>") ]))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "--help"
                                "--run"
                                "node"
                            ]
                            runner)
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Long))))
            )

            test (
                "a global rest option before the command takes the command name",
                fun _ ->
                    let globalRest =
                        Cli.create "app"
                        |> Cli.withCommands [ Command.create "build" (Args.succeed "built") ]
                        |> Cli.withGlobals (CliOption.create "--run" Value.string |> CliOption.rest)

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "build"
                                "--run"
                                "x"
                                "-h"
                            ]
                            globalRest)
                        (isEqualTo (
                            Ok(
                                CliResult.Parsed(
                                    [
                                        "x"
                                        "-h"
                                    ],
                                    "built",
                                    []
                                )
                            )
                        ))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "--run"
                                "x"
                                "build"
                            ]
                            globalRest)
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Short))))

                    let result =
                        Completion.complete
                            globalRest
                            [
                                "--run"
                                "x"
                                ""
                            ]

                    assertThat result.Candidates (isEqualTo [])
                    assertThat result.Directive (isEqualTo CompletionDirective.Default)
            )

            test (
                "a flag with rest reads its state from the environment",
                fun _ ->
                    let script =
                        Cli.create "app"
                        |> Cli.withArgs (
                            Flag.create "--script"
                            |> Flag.withEnvironmentVariable "SCRIPT"
                            |> Flag.rest "<ARGS>"
                        )

                    for text, expected in
                        [
                            "1", Some []
                            "0", None
                        ] do
                        assertThat
                            (Cli.parse (fun _ -> Some text) [] script)
                            (isEqualTo (Ok(CliResult.Parsed((), expected, []))))
            )

            test (
                "help shows what a rest option takes",
                fun context ->
                    snapshot context (Help.page runner HelpDetail.Short [] |> Help.render)
            )

            test (
                "completion after a rest option is the completion of the shell",
                fun _ ->
                    for words in
                        [
                            [
                                "--run"
                                ""
                            ]
                            [
                                "src"
                                "--run"
                                "node"
                                "-"
                            ]
                            [
                                "--script"
                                "--"
                            ]
                            [
                                "--run=node"
                                ""
                            ]
                        ] do
                        let result = Completion.complete runner words
                        assertThat result.Candidates (isEqualTo [])
                        assertThat result.Directive (isEqualTo CompletionDirective.Default)
            )

            test (
                "wrapping keeps the indentation and the alignment of a description",
                fun context ->
                    let description = "Variables:\n  A    first\n  LONG second word and more"

                    let render width (cli: Cli<unit, unit>) =
                        Help.page cli HelpDetail.Long []
                        |> Help.renderWith TextStyle.plain (Some width)

                    let empty = Cli.create "app" |> Cli.withArgs (Args.succeed ())

                    snapshotNamed
                        context
                        "width 80"
                        (empty |> Cli.withHelp description |> render 80)

                    snapshotNamed
                        context
                        "width 20"
                        (empty |> Cli.withHelp description |> render 20)

                    let option =
                        Cli.create "app"
                        |> Cli.withArgs (
                            Flag.create "--fast"
                            |> Flag.withHelp "Modes:\n  a  b"
                            |> Flag.bool
                            |> Args.map ignore
                        )

                    snapshotNamed context "option at width 80" (render 80 option)

                    snapshotNamed
                        context
                        "indented at width 5"
                        (empty |> Cli.withHelp "          a b" |> render 5)
            )

            test (
                "an alias of an option or a flag is the same as its name",
                fun _ ->
                    for arguments, expected in
                        [
                            [
                                "--lang"
                                "js"
                            ],
                            Ok(Some "js", true, [])
                            [
                                "--language"
                                "js"
                            ],
                            Ok(Some "js", true, [])
                            [
                                "--language=js"
                                "--no-colour"
                            ],
                            Ok(Some "js", false, [])
                            [
                                "--execute"
                                "node"
                                "--help"
                            ],
                            Ok(
                                None,
                                true,
                                [
                                    "node"
                                    "--help"
                                ]
                            )
                            [
                                "--lang"
                                "js"
                                "--language"
                                "py"
                            ],
                            Error [ CliErrorKind.RepeatedOption "--lang" ]
                            [ "--language" ],
                            Error [ CliErrorKind.MissingOptionValue("--language", "<js|py>") ]
                            [
                                "--langage"
                                "js"
                            ],
                            Error [ CliErrorKind.UnknownOption("--langage", Some "--language") ]
                        ] do
                        assertThat
                            (Cli.parse noEnvironment arguments aliased
                             |> Result.mapError (List.map _.Kind))
                            (isEqualTo (
                                expected
                                |> Result.map (fun value -> CliResult.Parsed((), value, []))
                            ))
            )

            test (
                "a missing value after an alias is not also a missing required option",
                fun _ ->
                    let required =
                        Cli.create "app"
                        |> Cli.withArgs (
                            CliOption.create "--lang" Value.string
                            |> CliOption.withAlias "--language"
                            |> CliOption.required
                        )

                    for arguments in
                        [
                            [ "--language" ]
                            [ "--languag" ]
                        ] do
                        match Cli.parse noEnvironment arguments required with
                        | Error errors -> assertThat errors.Length (isEqualTo 1)
                        | Ok _ -> failwith "expected an error"
            )

            test (
                "a global alias before the command takes its value",
                fun _ ->
                    let globalAlias =
                        Cli.create "app"
                        |> Cli.withCommands [ Command.create "build" (Args.succeed ()) ]
                        |> Cli.withGlobals (
                            CliOption.create "--cwd" Value.string
                            |> CliOption.withAlias "--directory"
                            |> CliOption.optional
                        )

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "--directory"
                                "src"
                                "build"
                            ]
                            globalAlias)
                        (isEqualTo (Ok(CliResult.Parsed(Some "src", (), []))))
            )

            test (
                "help shows the aliases",
                fun context ->
                    snapshot context (Help.page aliased HelpDetail.Short [] |> Help.render)
            )

            test (
                "completion knows the aliases",
                fun _ ->
                    let labels words =
                        (Completion.complete aliased words).Candidates |> List.map _.Label

                    assertThat (labels [ "--lang" ]) (isEqualTo [ "--lang" ])
                    assertThat (labels [ "--langu" ]) (isEqualTo [ "--language" ])

                    assertThat
                        (labels
                            [
                                "--language"
                                "j"
                            ])
                        (isEqualTo [ "js" ])

                    assertThat (labels [ "--language=j" ]) (isEqualTo [ "--language=js" ])

                    assertThat
                        (labels
                            [
                                "--language"
                                "js"
                                "--lang"
                            ])
                        (isEqualTo [])

                    assertThat (labels [ "--no-colou" ]) (isEqualTo [ "--no-colour" ])
            )

            test (
                "verify checks the aliases",
                fun _ ->
                    let problems alias =
                        Cli.create "app"
                        |> Cli.withArgs (
                            args {
                                let! _ = Flag.create "--watch" |> Flag.withNegation

                                and! _ =
                                    CliOption.create "--lang" Value.string
                                    |> CliOption.withAlias alias

                                return ()
                            }
                        )
                        |> Cli.verify
                        |> List.map _.Kind

                    assertThat (problems "--language") (isEqualTo [])

                    for alias, expected in
                        [
                            "--watch", CliProblemKind.DuplicateOption "--watch"
                            "--lang", CliProblemKind.DuplicateOption "--lang"
                            "--help", CliProblemKind.ReservedOption "--help"
                            "language", CliProblemKind.InvalidOptionName "language"
                            "--no-watch", CliProblemKind.UnreachableOption("--no-watch", "--watch")
                        ] do
                        assertThat (problems alias) (isEqualTo [ expected ])
            )

            test (
                "help is not a command by default",
                fun context ->
                    assertThat
                        (Cli.parse
                            noEnvironment
                            [ "help" ]
                            (Cli.create "app"
                             |> Cli.withArgs (
                                 Argument.create "<A>" Value.string |> Argument.required
                             )))
                        (isEqualTo (Ok(CliResult.Parsed((), "help", []))))

                    let help = Help.page helpCommandOff HelpDetail.Short [] |> Help.render
                    assertThat (help.Contains "Show the help of a command") isFalse
                    snapshot context help
            )

            test (
                "the help command shows the long help of a command",
                fun _ ->
                    for arguments, expected in
                        [
                            [ "help" ], []
                            [
                                "-v"
                                "help"
                            ],
                            []
                            [
                                "help"
                                "help"
                            ],
                            []
                            [
                                "help"
                                "--help"
                            ],
                            []
                            [
                                "help"
                                "build"
                            ],
                            [ "build" ]
                            [
                                "help"
                                "test"
                            ],
                            [ "test" ]
                            [
                                "help"
                                "test"
                                "js"
                            ],
                            [
                                "test"
                                "javascript"
                            ]
                            [
                                "help"
                                "test"
                                "js"
                                "-h"
                            ],
                            [
                                "test"
                                "javascript"
                            ]
                            [
                                "help"
                                "completion"
                            ],
                            [ "completion" ]
                        ] do
                        let result = Cli.parse noEnvironment arguments helpCommandOn

                        assertThat (result |> Result.map (fun _ -> ())) (isEqualTo (Ok()))

                        match result with
                        | Ok(CliResult.ShowHelp(path, HelpDetail.Long)) ->
                            assertThat path (isEqualTo expected)
                            Help.page helpCommandOn HelpDetail.Long path |> ignore
                        | other -> failwith $"unexpected {other}"
            )

            test (
                "the help command reports an unknown command",
                fun context ->
                    for arguments, expected in
                        [
                            [
                                "help"
                                "biuld"
                            ],
                            CliErrorKind.UnknownCommand("biuld", Some "build")
                            [
                                "help"
                                "test"
                                "jss"
                            ],
                            CliErrorKind.UnknownCommand("jss", None)
                            [
                                "help"
                                "build"
                                "x"
                            ],
                            CliErrorKind.UnexpectedArgument "x"
                            [
                                "help"
                                "--nope"
                            ],
                            CliErrorKind.UnknownOption("--nope", None)
                        ] do
                        let result = Cli.parse noEnvironment arguments helpCommandOn

                        assertThat
                            (result |> Result.mapError (List.map _.Kind))
                            (isEqualTo (Error [ expected ]))

                        match result with
                        | Error errors ->
                            let report =
                                Report.create helpCommandOn arguments errors |> Report.render

                            snapshotNamed context (String.concat " " arguments) report
                        | Ok _ -> ()
            )

            test (
                "only the root has the help command, and -- turns it into a value",
                fun _ ->
                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "build"
                                "help"
                            ]
                            helpCommandOn)
                        (isEqualTo (Ok(CliResult.Parsed(false, "help", []))))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "--"
                                "help"
                            ]
                            helpCommandOn)
                        (isEqualTo (Ok(CliResult.Parsed(false, "help", []))))
            )

            test (
                "a CLI without commands can have the help command",
                fun _ ->
                    let leaf =
                        Cli.create "app"
                        |> Cli.withHelpCommand
                        |> Cli.withArgs (Argument.create "<A>" Value.string |> Argument.required)

                    assertThat
                        (Cli.parse noEnvironment [ "help" ] leaf)
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Long))))
            )

            test (
                "help, completion and verify know the help command",
                fun context ->
                    snapshot context (Help.page helpCommandOn HelpDetail.Short [] |> Help.render)

                    let labels words =
                        (Completion.complete helpCommandOn words).Candidates |> List.map _.Label

                    assertThat (labels [ "h" ]) (isEqualTo [ "help" ])

                    assertThat
                        (labels
                            [
                                "help"
                                ""
                            ])
                        (isEqualTo
                            [
                                "build"
                                "test"
                                "completion"
                            ])

                    assertThat
                        (labels
                            [
                                "help"
                                "test"
                                ""
                            ])
                        (isEqualTo [ "javascript" ])

                    assertThat
                        (labels
                            [
                                "help"
                                "build"
                                ""
                            ])
                        (isEqualTo [])

                    let commands = Cli.withCommands [ Command.create "help" (Args.succeed ()) ]

                    assertThat (Cli.create "app" |> commands |> Cli.verify) (isEqualTo [])

                    assertThat
                        (Cli.create "app"
                         |> commands
                         |> Cli.withHelpCommand
                         |> Cli.verify
                         |> List.map _.Kind)
                        (isEqualTo [ CliProblemKind.ReservedCommand "help" ])
            )

            test (
                "a repeated option points at the second option name",
                fun _ ->
                    let option = CliOption.create "--lang" Value.string

                    for args in
                        [
                            option |> CliOption.optional |> Args.map ignore
                            option |> CliOption.required |> Args.map ignore
                            option |> CliOption.defaultTo "js" |> Args.map ignore
                        ] do
                        match
                            Cli.create "app"
                            |> Cli.withArgs args
                            |> Cli.parse
                                noEnvironment
                                [
                                    "--lang"
                                    "js"
                                    "--lang"
                                    "py"
                                ]
                        with
                        | Error [ error ] ->
                            assertThat error.Source (isEqualTo (Some(Source.CommandLine 2)))
                        | other -> failwith $"unexpected {other}"
            )

            test (
                "a group inside a heading keeps the heading",
                fun _ ->
                    let heading =
                        args {
                            let! _ = Flag.create "--fast"

                            and! _ =
                                Args.oneOf
                                    [
                                        Flag.create "--red" |> Flag.bool
                                        Flag.create "--blue" |> Flag.bool
                                    ]
                                |> Args.optional

                            return ()
                        }
                        |> Args.withHeading "Style"

                    let page =
                        Help.page (Cli.create "app" |> Cli.withArgs heading) HelpDetail.Short []

                    assertThat
                        (page.Sections |> List.map _.Heading)
                        (isEqualTo
                            [
                                "Options"
                                "Style"
                                "Style (at most one of)"
                            ])
            )

            test (
                "a token with many short flags does not overflow the stack",
                fun _ ->
                    let count = 200000

                    let result =
                        Cli.create "app"
                        |> Cli.withArgs (
                            Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.count
                        )
                        |> Cli.parse noEnvironment [ "-" + String.replicate count "v" ]

                    assertThat result (isEqualTo (Ok(CliResult.Parsed((), count, []))))
            )

            test (
                "help shows the examples of a group before those of its default command",
                fun _ ->
                    let cli =
                        Cli.create "app"
                        |> Cli.withCommands
                            [
                                Command.group
                                    "test"
                                    [
                                        Command.create "unit" (Args.succeed ())
                                        |> Command.asDefault
                                        |> Command.withExample "app test unit"
                                    ]
                                |> Command.withExample "app test"
                            ]

                    assertThat
                        (Help.page cli HelpDetail.Long [ "test" ]).Examples
                        (isEqualTo
                            [
                                "app test"
                                "app test unit"
                            ])

                    assertThat (Help.page cli HelpDetail.Short [ "test" ]).Examples (isEqualTo [])
            )

            test (
                "compinit finds the zsh script in fpath",
                fun _ ->
                    let firstLine (name: string) =
                        (Completion.script Shell.Zsh name).Split('\n').[0]

                    assertThat (firstLine "my-app") (isEqualTo "#compdef my-app")
                    assertThat (firstLine "./build.sh") (isEqualTo "#compdef build.sh")
            )

            test (
                "a long command line does not overflow the stack",
                fun _ ->
                    let count = 100000

                    let repeat (tokens: string list) =
                        List.replicate count tokens |> List.concat

                    let parse (arguments: string list) (args: Args<'T>) =
                        Cli.create "app"
                        |> Cli.withCommands [ Command.create "run" args ]
                        |> Cli.withGlobals (Flag.create "--global" |> Flag.count)
                        |> Cli.parse noEnvironment arguments

                    let isParsed (arguments: string list) (args: Args<'T>) =
                        match parse arguments args with
                        | Ok(CliResult.Parsed _) -> ()
                        | Ok _ -> failwith "unexpected result"
                        | Error errors -> failwith $"%i{errors.Length} unexpected errors"

                    let many =
                        CliOption.create "--name" Value.string
                        |> CliOption.withShort 'n'
                        |> CliOption.many

                    let rest = CliOption.create "--exec" Value.string |> CliOption.rest

                    many
                    |> isParsed (
                        "run"
                        :: repeat
                            [
                                "--name"
                                "x"
                            ]
                    )

                    many |> isParsed ("run" :: repeat [ "--name=x" ])

                    many
                    |> isParsed (
                        "run"
                        :: repeat
                            [
                                "-n"
                                "x"
                            ]
                    )

                    many |> isParsed ("run" :: repeat [ "-nx" ])
                    many |> isParsed (repeat [ "--global" ] @ [ "run" ])
                    rest |> isParsed ("run" :: "--exec" :: repeat [ "x" ])
                    Args.rest "<ARGS>" |> isParsed ("run" :: "--" :: repeat [ "x" ])

                    Argument.create "<FILE>" Value.string
                    |> Argument.many
                    |> isParsed ("run" :: repeat [ "x" ])

                    match parse ("run" :: repeat [ "x" ]) (Args.succeed ()) with
                    | Error errors -> assertThat errors.Length (isEqualTo count)
                    | Ok _ -> failwith "unexpected result"
            )

            test (
                "a command option before the command name does not take a value after it",
                fun _ ->
                    let cli =
                        Cli.create "app"
                        |> Cli.withCommands
                            [
                                Command.create
                                    "build"
                                    (args {
                                        let! port =
                                            CliOption.create "--port" Value.string
                                            |> CliOption.withShort 'p'
                                            |> CliOption.optional

                                        and! files =
                                            Argument.create "<FILE>" Value.string |> Argument.many

                                        return port, files
                                    })
                            ]

                    let parse line =
                        Cli.parse noEnvironment line cli |> errorKinds

                    assertThat
                        (parse
                            [
                                "--port"
                                "build"
                                "a.txt"
                            ])
                        (isEqualTo [ CliErrorKind.MissingOptionValue("--port", "<VALUE>") ])

                    assertThat
                        (parse
                            [
                                "-p"
                                "build"
                                "a.txt"
                            ])
                        (isEqualTo [ CliErrorKind.MissingOptionValue("-p", "<VALUE>") ])

                    assertThat
                        (parse
                            [
                                "--port=80"
                                "build"
                                "a.txt"
                            ])
                        (isEqualTo [])
            )

            test (
                "-h after flags shows help",
                fun _ ->
                    let cli =
                        Cli.create "app"
                        |> Cli.withGlobals (
                            Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.bool
                        )
                        |> Cli.withCommands [ Command.create "build" (Args.succeed ()) ]

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "build"
                                "-vh"
                            ]
                            cli)
                        (isEqualTo (Ok(CliResult.ShowHelp([ "build" ], HelpDetail.Short))))

                    assertThat
                        (Cli.parse noEnvironment [ "-vh" ] cli)
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Short))))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "build"
                                "--help=x"
                            ]
                            cli
                         |> errorKinds)
                        (isEqualTo [ CliErrorKind.UnexpectedValue "--help" ])
            )

            test (
                "negated flags",
                fun _ ->
                    let parse args line =
                        Cli.create "app" |> Cli.withArgs args |> Cli.parse noEnvironment line

                    let flag = Flag.create "--run" |> Flag.withShort 'r' |> Flag.withNegation

                    assertThat
                        (parse (Flag.bool flag) [ "--no-run=false" ] |> errorKinds)
                        (isEqualTo [ CliErrorKind.UnexpectedValue "--no-run" ])

                    let count line = parse (Flag.count flag) line

                    assertThat
                        (count
                            [
                                "-rr"
                                "--no-run"
                            ])
                        (isEqualTo (Ok(CliResult.Parsed((), 0, []))))

                    assertThat
                        (count
                            [
                                "--no-run"
                                "-rr"
                            ])
                        (isEqualTo (Ok(CliResult.Parsed((), 2, []))))

                    let rest line = parse (Flag.rest "<ARGS>" flag) line

                    assertThat
                        (rest
                            [
                                "--no-run"
                                "--run"
                                "x"
                            ])
                        (isEqualTo (Ok(CliResult.Parsed((), Some [ "x" ], []))))

                    assertThat
                        (rest
                            [
                                "-rr"
                                "x"
                                "true"
                            ])
                        (isEqualTo (
                            Ok(
                                CliResult.Parsed(
                                    (),
                                    Some
                                        [
                                            "x"
                                            "true"
                                        ],
                                    []
                                )
                            )
                        ))
            )

            test (
                "an exception in a value is a usage error",
                fun _ ->
                    let value = Value.create "<X>" (fun _ -> failwith "boom")

                    let errors =
                        Cli.create "app"
                        |> Cli.withArgs (CliOption.create "--x" value |> CliOption.optional)
                        |> Cli.parse
                            noEnvironment
                            [
                                "--x"
                                "a"
                            ]
                        |> errorKinds

                    assertThat
                        errors
                        (isEqualTo [ CliErrorKind.InvalidValue("--x", "'a' is not valid: boom") ])
            )

            test (
                "an option without its value gives one error",
                fun _ ->
                    let group =
                        Args.oneOf
                            [
                                CliOption.create "--url" Value.string |> CliOption.required
                                CliOption.create "--path" Value.string |> CliOption.required
                            ]

                    let errors =
                        Cli.create "app"
                        |> Cli.withArgs group
                        |> Cli.parse noEnvironment [ "--url" ]
                        |> errorKinds

                    assertThat
                        errors
                        (isEqualTo [ CliErrorKind.MissingOptionValue("--url", "<VALUE>") ])
            )

            test (
                "help of groups",
                fun _ ->
                    let name long =
                        CliOption.create long Value.string |> CliOption.required

                    let cli =
                        Cli.create "app"
                        |> Cli.withGlobals (
                            Args.map2
                                (fun _ _ -> ())
                                (Args.oneOf
                                    [
                                        name "--token"
                                        name "--key"
                                    ])
                                (name "--user")
                        )
                        |> Cli.withCommands
                            [
                                Command.create
                                    "build"
                                    (Args.oneOf
                                        [
                                            Argument.create "<FILE>" Value.string
                                            |> Argument.required
                                            name "--all"
                                        ])
                            ]

                    let page = Help.page cli HelpDetail.Short [ "build" ]

                    assertThat page.Usage (isEqualTo "app build [OPTIONS] --user <VALUE> [<FILE>]")

                    assertThat
                        (page.Sections |> List.map _.Heading)
                        (isEqualTo
                            [
                                "Arguments"
                                "Options"
                                "Options (one of)"
                                "Global options"
                                "Global options (one of)"
                            ])

                    assertThat
                        (Help.page cli HelpDetail.Short []).Usage
                        (isEqualTo "app [OPTIONS] --user <VALUE> <COMMAND>")
            )

            test (
                "short help stops at a CRLF paragraph",
                fun _ ->
                    let cli =
                        Cli.create "app"
                        |> Cli.withHelp "One\r\n\r\nTwo"
                        |> Cli.withArgs (Args.succeed ())

                    assertThat (Help.page cli HelpDetail.Short []).Description (isEqualTo "One")
            )

            test (
                "verify finds unreachable arguments and invalid names",
                fun _ ->
                    let kinds args =
                        Cli.create "app" |> Cli.withArgs args |> Cli.verify |> List.map _.Kind

                    let argument name =
                        Argument.create name Value.string |> Argument.required

                    assertThat
                        (kinds (
                            Args.map2
                                (fun _ _ -> ())
                                (Args.optional (argument "<A>"))
                                (argument "<B>")
                        ))
                        (isEqualTo [ CliProblemKind.RequiredAfterOptional "<B>" ])

                    assertThat
                        (kinds (
                            Args.oneOf
                                [
                                    argument "<A>"
                                    argument "<B>"
                                ]
                        ))
                        (isEqualTo [ CliProblemKind.RequiredAfterOptional "<B>" ])

                    assertThat
                        (kinds (
                            Args.optional (
                                Args.map2 (fun _ _ -> ()) (argument "<A>") (argument "<B>")
                            )
                        ))
                        (isEqualTo [])

                    assertThat
                        (kinds (Flag.create "v" |> Flag.withNegation |> Flag.bool))
                        (isEqualTo [ CliProblemKind.InvalidOptionName "v" ])

                    assertThat
                        (kinds (Flag.create "--a=b" |> Flag.bool))
                        (isEqualTo [ CliProblemKind.InvalidOptionName "--a=b" ])

                    let commands =
                        Cli.create "app"
                        |> Cli.withGlobals (Flag.create "--no-x" |> Flag.bool)
                        |> Cli.withCommands
                            [
                                Command.create
                                    "-x"
                                    (Flag.create "--x" |> Flag.withNegation |> Flag.bool)
                            ]
                        |> Cli.verify
                        |> List.map _.Kind

                    assertThat
                        commands
                        (isEqualTo
                            [
                                CliProblemKind.InvalidCommandName "-x"
                                CliProblemKind.UnreachableOption("--no-x", "--x")
                            ])
            )

            test (
                "suggestions",
                fun _ ->
                    let suggestion line =
                        Cli.create "app"
                        |> Cli.withHelpCommand
                        |> Cli.withCommands
                            [
                                Command.create
                                    "ls"
                                    (Flag.create "--color" |> Flag.withNegation |> Flag.bool)
                            ]
                        |> Cli.parse noEnvironment line
                        |> errorKinds
                        |> List.map (
                            function
                            | CliErrorKind.UnknownCommand(_, suggestion)
                            | CliErrorKind.UnknownOption(_, suggestion) -> suggestion
                            | _ -> None
                        )

                    assertThat (suggestion [ "rm" ]) (isEqualTo [ None ])
                    assertThat (suggestion [ "hepl" ]) (isEqualTo [ Some "help" ])
                    assertThat (suggestion [ "complation" ]) (isEqualTo [ Some "completion" ])

                    assertThat
                        (suggestion
                            [
                                "ls"
                                "--hlep"
                            ])
                        (isEqualTo [ Some "--help" ])

                    assertThat
                        (suggestion
                            [
                                "ls"
                                "--n-color"
                            ])
                        (isEqualTo [ Some "--no-color" ])
            )

            test (
                "an error report shows control characters as text",
                fun _ ->
                    let cli = Cli.create "app" |> Cli.withArgs (Args.succeed ())
                    let line = [ "a\nb" ]

                    match Cli.parse noEnvironment line cli with
                    | Ok _ -> failwith "unexpected result"
                    | Error errors ->
                        let location = (Report.create cli line errors).Entries.Head.Location.Value
                        assertThat location.CommandLine (isEqualTo "app a\\nb")
                        assertThat location.Length (isEqualTo 4)
            )

            test (
                "an error message shows the control characters of a value as text",
                fun _ ->
                    let cli =
                        Cli.create "app"
                        |> Cli.withArgs (
                            CliOption.create "--port" Value.int
                            |> CliOption.withEnvironmentVariable "PORT"
                            |> CliOption.required
                        )

                    let messages environment line =
                        match Cli.parse environment line cli with
                        | Ok _ -> failwith "unexpected result"
                        | Error errors -> errors |> List.map CliError.message

                    assertThat
                        (messages
                            noEnvironment
                            [
                                "--port"
                                "x\u001b]0;title\u0007\r"
                            ])
                        (isEqualTo [ "--port: 'x\\x1b]0;title\\x07\\r' is not an integer" ])

                    assertThat
                        (CliError.message (
                            CliError.create (CliErrorKind.Validation "first\r\nsecond") None
                        ))
                        (isEqualTo "first\nsecond")

                    assertThat
                        (messages
                            (fun name ->
                                if name = "PORT" then
                                    Some "\u001b[31m"
                                else
                                    None
                            )
                            [])
                        (isEqualTo
                            [
                                "--port: '\\x1b[31m' is not an integer (from environment variable PORT)"
                            ])
            )

            test (
                "completion reads the words as the parser does",
                fun _ ->
                    let choice keys =
                        Value.choice (keys |> List.map (fun key -> key, key))

                    let ignored args = Args.map ignore args

                    let cli =
                        Cli.create "app"
                        |> Cli.withVersion "1"
                        |> Cli.withGlobals (
                            args {
                                let! _ =
                                    Args.optional (
                                        Args.oneOf
                                            [
                                                Flag.create "--quiet" |> Flag.bool
                                                Flag.create "--loud" |> Flag.bool
                                            ]
                                    )

                                and! _ =
                                    CliOption.create
                                        "--format"
                                        (choice
                                            [
                                                "json"
                                                "text"
                                            ])
                                    |> CliOption.optional

                                and! _ =
                                    CliOption.create "--message" Value.string
                                    |> CliOption.withShort 'm'
                                    |> CliOption.optional

                                and! _ = Flag.create "--no-cache" |> Flag.bool
                                return ()
                            }
                        )
                        |> Cli.withCommands
                            [
                                Command.create
                                    "exec"
                                    (Args.map2
                                        (fun _ _ -> ())
                                        (Argument.create "<C>" Value.string |> Argument.required)
                                        (Args.rest "<ARGS>"))
                                |> Command.stopParsingAtFirstPositional
                                Command.create
                                    "one"
                                    (Args.oneOf
                                        [
                                            Argument.create
                                                "<T>"
                                                (choice
                                                    [
                                                        "t1"
                                                        "t2"
                                                    ])
                                            |> Argument.required
                                            |> ignored
                                            Flag.create "--all" |> Flag.bool |> ignored
                                        ])
                                Command.create
                                    "fail"
                                    (Argument.create
                                        "<F>"
                                        (Value.string
                                         |> Value.withCompletion (fun _ -> failwith "boom"))
                                     |> Argument.required
                                     |> ignored)
                            ]

                    let complete words =
                        (Completion.complete cli words).Candidates |> List.map _.Label

                    assertThat
                        (Completion.complete
                            cli
                            [
                                "exec"
                                "node"
                                "-"
                            ])
                            .Directive
                        (isEqualTo CompletionDirective.Default)

                    assertThat
                        (complete [ "--format=" ])
                        (isEqualTo
                            [
                                "--format=json"
                                "--format=text"
                            ])

                    assertThat
                        (complete
                            [
                                "--quiet"
                                "--l"
                            ])
                        (isEqualTo [])

                    assertThat
                        (complete
                            [
                                "one"
                                "t1"
                                "--a"
                            ])
                        (isEqualTo [])

                    assertThat
                        (complete
                            [
                                "one"
                                "--all"
                                "t"
                            ])
                        (isEqualTo [])

                    assertThat
                        (complete
                            [
                                "one"
                                "t"
                            ])
                        (isEqualTo
                            [
                                "t1"
                                "t2"
                            ])

                    assertThat
                        (complete
                            [
                                "one"
                                "--message"
                                "--format"
                                "t"
                            ])
                        (isEqualTo
                            [
                                "t1"
                                "t2"
                            ])

                    assertThat
                        (complete
                            [
                                "one"
                                "--message"
                                "--"
                                "--for"
                            ])
                        (isEqualTo [ "--format" ])

                    assertThat
                        (complete
                            [
                                "one"
                                "-mall"
                                "--al"
                            ])
                        (isEqualTo [ "--all" ])

                    assertThat
                        (complete
                            [
                                "one"
                                "--no-cache"
                                "--no"
                            ])
                        (isEqualTo [])

                    assertThat
                        (complete
                            [
                                "fail"
                                ""
                            ])
                        (isEqualTo [])

                    assertThat (complete [ "--v" ]) (isEqualTo [ "--version" ])
            )

            test (
                "completion scripts of similar names do not share a function",
                fun _ ->
                    let firstLine (name: string) =
                        (Completion.script Shell.Bash name).Split('\n').[0]

                    assertThat (firstLine "my-app" = firstLine "my.app") (isEqualTo false)
            )

            testAsync (
                "an exception outside the handler is an error",
                async {
                    let! outcome =
                        Cli.create "app"
                        |> Cli.withConfiguration (fun _ -> failwith "bad json")
                        |> Cli.withArgs (
                            CliOption.create "--x" Value.string
                            |> CliOption.withConfigurationKey "x"
                            |> CliOption.optional
                        )
                        |> Run.runIn
                            (fun runtime ->
                                { runtime with
                                    ShowExceptionDetails = false
                                }
                            )
                            []
                            (fun _ _ _ -> System.Threading.Tasks.Task.FromResult 0)

                    assertThat outcome.Code (isEqualTo 1)
                    assertThat outcome.Error (isEqualTo [ "error: bad json" ])
                }
            )

            test (
                "environment variables and configuration select a group",
                fun _ ->
                    let option name =
                        CliOption.create ("--" + name) Value.string
                        |> CliOption.withEnvironmentVariable (name.ToUpperInvariant())
                        |> CliOption.withConfigurationKey name
                        |> CliOption.required

                    let run args configuration environment arguments =
                        let lookup values name =
                            values |> List.tryFind (fst >> (=) name) |> Option.map snd

                        Cli.create "app"
                        |> Cli.withArgs args
                        |> Cli.withConfiguration (lookup configuration)
                        |> Cli.parse (lookup environment) arguments
                        |> function
                            | Ok(CliResult.Parsed((), value, _)) -> Ok value
                            | Ok _ -> failwith "unexpected result"
                            | Error errors -> Error(errors |> List.map CliError.message)

                    let credentials =
                        Args.map2 (fun user token -> user, token) (option "user") (option "token")
                        |> Args.optional

                    assertThat (run credentials [] [] []) (isEqualTo (Ok None))

                    assertThat
                        (run credentials [ "token", "t" ] [ "USER", "u" ] [])
                        (isEqualTo (Ok(Some("u", "t"))))

                    assertThat
                        (run credentials [] [ "USER", "u" ] [])
                        (isEqualTo (
                            Error
                                [
                                    "missing required option --token <VALUE> (or set TOKEN or configuration key token)"
                                ]
                        ))

                    let source =
                        Args.oneOf
                            [
                                option "url"
                                option "file"
                            ]

                    assertThat (run source [] [ "URL", "u" ] []) (isEqualTo (Ok "u"))
                    assertThat (run source [ "file", "f" ] [] []) (isEqualTo (Ok "f"))

                    assertThat
                        (run
                            source
                            []
                            [ "URL", "u" ]
                            [
                                "--file"
                                "f"
                            ])
                        (isEqualTo (Ok "f"))

                    assertThat
                        (run
                            source
                            []
                            [
                                "URL", "u"
                                "FILE", "f"
                            ]
                            [])
                        (isEqualTo (
                            Error
                                [
                                    "--url cannot be used with --file (from environment variable FILE)"
                                ]
                        ))

                    let flag =
                        Flag.create "--ci"
                        |> Flag.withEnvironmentVariable "CI"
                        |> Flag.bool
                        |> Args.optional

                    assertThat (run flag [] [ "CI", "false" ] []) (isEqualTo (Ok None))
                    assertThat (run flag [] [ "CI", "1" ] []) (isEqualTo (Ok(Some true)))

                    let withDefault =
                        CliOption.create "--port" Value.int
                        |> CliOption.defaultTo 80
                        |> Args.optional

                    assertThat (run withDefault [] [] []) (isEqualTo (Ok None))
            )

            testAsync (
                "an exception after a cancellation is shown, with the interrupted code",
                async {
                    use cancellation = new System.Threading.CancellationTokenSource()

                    let! outcome =
                        Cli.create "app"
                        |> Cli.withArgs (Args.succeed ())
                        |> Run.runIn
                            (fun runtime ->
                                { runtime with
                                    ShowExceptionDetails = false
                                    CancellationToken = cancellation.Token
                                }
                            )
                            []
                            (fun _ _ _ ->
                                cancellation.Cancel()
                                failwith "child failed"
                            )

                    assertThat outcome.Code (isEqualTo 130)
                    assertThat outcome.Error (isEqualTo [ "error: child failed" ])
                }
            )

            test (
                "the completion script of a relative path checks for the marker",
                fun _ ->
                    for shell in Shell.all do
                        let hasMarker name =
                            (Completion.script shell name).Contains "easybuild-cli: completion"

                        assertThat (hasMarker "./build.sh") (isEqualTo true)
                        assertThat (hasMarker "my-app") (isEqualTo false)
                        assertThat (hasMarker "/opt/my-app") (isEqualTo false)
                        assertThat (hasMarker "C:\\my-app.exe") (isEqualTo false)
            )

            test (
                "the zsh and PowerShell scripts read and write quotes",
                fun _ ->
                    let contains (shell: Shell) (text: string) =
                        (Completion.script shell "my-app").Contains text

                    assertThat
                        (contains Shell.Zsh "\"${(@Q)words[2,CURRENT-1]}\" \"${(Q)PREFIX}\"")
                        (isEqualTo true)

                    assertThat
                        (contains Shell.PowerShell "EscapeSingleQuotedStringContent($text)")
                        (isEqualTo true)
            )

            test (
                "help, errors, parsing and completion read the same value settings of a definition",
                fun _ ->
                    let modeCli =
                        Cli.create "m"
                        |> Cli.withArgs (
                            Args.map2
                                (fun mode level -> mode, level)
                                (CliOption.create
                                    "--mode"
                                    (Value.choice
                                        [
                                            "fast", "fast"
                                            "slow", "slow"
                                        ])
                                 |> CliOption.required)
                                (Argument.create
                                    "<LEVEL>"
                                    (Value.choice
                                        [
                                            "low", 1
                                            "high", 2
                                        ])
                                 |> Argument.optional)
                        )

                    let kinds arguments =
                        match Cli.parse noEnvironment arguments modeCli with
                        | Error errors -> errors |> List.map _.Kind
                        | other -> failwith $"expected errors but got %A{other}"

                    let help = Help.page modeCli HelpDetail.Long [] |> Help.render

                    assertThat (help.Contains "--mode <fast|slow>") isTrue

                    assertThat
                        (kinds [])
                        (isEqualTo
                            [
                                CliErrorKind.MissingRequiredOption(
                                    "--mode",
                                    "<fast|slow>",
                                    None,
                                    None
                                )
                            ])

                    match
                        kinds
                            [
                                "--mode"
                                "x"
                            ]
                    with
                    | [ CliErrorKind.InvalidValue("--mode", _) ] -> ()
                    | other -> failwith $"expected an invalid value but got %A{other}"

                    assertThat
                        ((Completion.complete
                            modeCli
                            [
                                "--mode"
                                ""
                            ])
                             .Candidates
                         |> List.map _.Label)
                        (isEqualTo
                            [
                                "fast"
                                "slow"
                            ])

                    assertThat
                        ((Completion.complete
                            modeCli
                            [
                                "--mode"
                                "fast"
                                ""
                            ])
                             .Candidates
                         |> List.map _.Label
                         |> List.filter (fun label -> not (label.StartsWith "-")))
                        (isEqualTo
                            [
                                "low"
                                "high"
                            ])
            )

            test (
                "an option before a command name does not select the default command",
                fun _ ->
                    let port = CliOption.create "--port" Value.int |> CliOption.defaultTo 8080

                    let command name =
                        Args.map2
                            (fun port target -> name, port, target)
                            port
                            (Argument.create "<TARGET>" Value.string |> Argument.optional)
                        |> Command.create name

                    let cli asDefault =
                        Cli.create "app"
                        |> Cli.withCommands
                            [
                                command "serve" |> asDefault
                                command "deploy"
                            ]

                    let commands asDefault line =
                        Cli.parse noEnvironment line (cli asDefault)
                        |> Result.map (
                            function
                            | CliResult.Parsed((), parsed, _) -> Some parsed
                            | _ -> None
                        )
                        |> Result.mapError (List.map _.Kind)

                    for asDefault in
                        [
                            Command.asDefault
                            id
                        ] do
                        assertThat
                            (commands
                                asDefault
                                [
                                    "--port=1"
                                    "deploy"
                                ])
                            (isEqualTo (Ok(Some("deploy", 1, None))))

                        assertThat
                            (commands
                                asDefault
                                [
                                    "--port"
                                    "1"
                                    "deploy"
                                ])
                            (isEqualTo (
                                Error [ CliErrorKind.MissingOptionValue("--port", "<INTEGER>") ]
                            ))

                    assertThat
                        (commands
                            Command.asDefault
                            [
                                "--port"
                                "1"
                                "x"
                            ])
                        (isEqualTo (Ok(Some("serve", 1, Some "x"))))

                    let named (cli: Cli<'Globals, string * int * string option>) line =
                        Cli.parse noEnvironment line cli
                        |> Result.map (
                            function
                            | CliResult.Parsed(_, (name, _, _), _) -> name
                            | _ -> ""
                        )

                    let withGlobal =
                        cli Command.asDefault
                        |> Cli.withGlobals (
                            CliOption.create "--env" Value.string |> CliOption.optional
                        )

                    assertThat
                        (named
                            withGlobal
                            [
                                "--port=1"
                                "--env"
                                "prod"
                                "deploy"
                            ])
                        (isEqualTo (Ok "deploy"))

                    let withRest =
                        Cli.create "app"
                        |> Cli.withCommands
                            [
                                command "serve" |> Command.asDefault
                                command "deploy"
                                CliOption.create "--port" Value.string
                                |> CliOption.rest
                                |> Args.map (fun _ -> "run", 0, None)
                                |> Command.create "run"
                            ]

                    assertThat
                        (named
                            withRest
                            [
                                "--port=1"
                                "deploy"
                            ])
                        (isEqualTo (Ok "deploy"))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "--port"
                                "--help"
                            ]
                            (cli id))
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Long))))
            )

            test (
                "an option before a built-in command name does not select the default command",
                fun _ ->
                    let cli asDefault =
                        Cli.create "app"
                        |> Cli.withHelpCommand
                        |> Cli.withCommands
                            [
                                args {
                                    let! verbose =
                                        Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.bool

                                    and! _ =
                                        CliOption.create "--output" Value.string
                                        |> CliOption.optional

                                    and! files =
                                        Argument.create "<FILE>" Value.string |> Argument.many

                                    return verbose, files
                                }
                                |> Command.create "build"
                                |> asDefault

                                Command.create "test" (Args.succeed (false, []))
                            ]

                    let parse asDefault line =
                        Cli.parse noEnvironment line (cli asDefault)
                        |> Result.mapError (List.map _.Kind)

                    for line in
                        [
                            [
                                "-v"
                                "help"
                            ]
                            [
                                "-v"
                                "completion"
                                "bash"
                            ]
                            [
                                "--output"
                                "help"
                            ]
                            [
                                "--output"
                                "completion"
                                "bash"
                            ]
                        ] do
                        assertThat (parse Command.asDefault line) (isEqualTo (parse id line))
            )

            test (
                "a short bundle of a command flag and a global option takes the next token as its value",
                fun _ ->
                    let cli asDefault =
                        Cli.create "app"
                        |> Cli.withGlobals (
                            args {
                                let! config =
                                    CliOption.create "--config" Value.string
                                    |> CliOption.withShort 'c'
                                    |> CliOption.optional

                                and! _ = Flag.create "--quiet" |> Flag.withShort 'q' |> Flag.bool
                                return config
                            }
                        )
                        |> Cli.withCommands
                            [
                                args {
                                    let! _ =
                                        CliOption.create "--port" Value.string
                                        |> CliOption.withShort 'p'
                                        |> CliOption.optional

                                    and! verbose =
                                        Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.bool

                                    and! files =
                                        Argument.create "<FILE>" Value.string |> Argument.many

                                    return verbose, files
                                }
                                |> Command.create "build"
                                |> asDefault

                                Command.create "test" (Args.succeed (false, []))
                            ]

                    let parse asDefault line =
                        Cli.parse noEnvironment line (cli asDefault)
                        |> Result.mapError (List.map _.Kind)

                    assertThat
                        (parse
                            id
                            [
                                "-vc"
                                "x"
                                "build"
                            ])
                        (isEqualTo (Ok(CliResult.Parsed(Some "x", (true, []), []))))

                    assertThat
                        (parse
                            Command.asDefault
                            [
                                "-vc"
                                "x"
                                "test"
                            ])
                        (isEqualTo (
                            parse
                                Command.asDefault
                                [
                                    "-v"
                                    "-c"
                                    "x"
                                    "test"
                                ]
                        ))
            )

            test (
                "the value of a command option before the command name is not an argument of the command",
                fun _ ->
                    let cli =
                        Cli.create "app"
                        |> Cli.withCommands
                            [
                                CliOption.create "--port" Value.string
                                |> CliOption.withShort 'p'
                                |> CliOption.optional
                                |> Command.create "serve"
                            ]

                    for line in
                        [
                            [
                                "--port"
                                "80"
                                "serve"
                            ]
                            [
                                "-p"
                                "80"
                                "serve"
                            ]
                        ] do
                        assertThat
                            (Cli.parse noEnvironment line cli |> Result.mapError (List.map _.Kind))
                            (isEqualTo (
                                Error [ CliErrorKind.MissingOptionValue(line.Head, "<VALUE>") ]
                            ))
            )

            test (
                "completion gives a value to the option at the end of a short bundle with an unknown short option",
                fun _ ->
                    let cli =
                        Cli.create "app"
                        |> Cli.withArgs (
                            args {
                                let! port =
                                    CliOption.create "--port" Value.int
                                    |> CliOption.withShort 'p'
                                    |> CliOption.optional

                                and! _ = Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.bool

                                and! name =
                                    Argument.create
                                        "<NAME>"
                                        (Value.choice
                                            [
                                                "alpha", 1
                                                "beta", 2
                                            ])
                                    |> Argument.optional

                                return port, name
                            }
                        )

                    let labels words =
                        (Completion.complete cli words).Candidates |> List.map _.Label

                    assertThat
                        (labels
                            [
                                "-zp"
                                ""
                            ])
                        (isEqualTo [])

                    assertThat
                        (labels
                            [
                                "-zp"
                                "80"
                                ""
                            ])
                        (isEqualTo
                            [
                                "alpha"
                                "beta"
                            ])
            )

            test (
                "an option before a command name is read the same with options that share a name",
                fun _ ->
                    let kinds (cli: Cli<unit, string>) line =
                        Cli.parse noEnvironment line cli
                        |> Result.map (
                            function
                            | CliResult.Parsed((), parsed, _) -> parsed
                            | _ -> ""
                        )
                        |> Result.mapError (List.map _.Kind >> List.sortBy string)

                    let port =
                        Cli.create "app"
                        |> Cli.withCommands
                            [
                                CliOption.create "--port" Value.string
                                |> CliOption.withShort 'p'
                                |> CliOption.optional
                                |> Args.map (fun _ -> "serve")
                                |> Command.create "serve"
                            ]

                    assertThat
                        (kinds
                            port
                            [
                                "-zp"
                                "80"
                                "serve"
                            ])
                        (isEqualTo (
                            kinds
                                port
                                [
                                    "-z"
                                    "-p"
                                    "80"
                                    "serve"
                                ]
                        ))

                    let mode =
                        Cli.create "app"
                        |> Cli.withCommands
                            [
                                Flag.create "--mode"
                                |> Flag.bool
                                |> Args.map (fun _ -> "inspect")
                                |> Command.create "inspect"
                                CliOption.create "--mode" Value.string
                                |> CliOption.optional
                                |> Args.map (fun _ -> "serve")
                                |> Command.create "serve"
                            ]

                    assertThat
                        (kinds
                            mode
                            [
                                "--mode"
                                "x"
                                "serve"
                            ])
                        (isEqualTo (Error [ CliErrorKind.MissingOptionValue("--mode", "<VALUE>") ]))

                    let run =
                        Cli.create "app"
                        |> Cli.withCommands
                            [
                                CliOption.create "--run" Value.string
                                |> CliOption.withShort 's'
                                |> CliOption.optional
                                |> Args.map (fun _ -> "build")
                                |> Command.create "build"
                                |> Command.asDefault
                                CliOption.create "--run" Value.string
                                |> CliOption.withShort 'r'
                                |> CliOption.rest
                                |> Args.map (fun _ -> "exec")
                                |> Command.create "exec"
                            ]

                    assertThat
                        (kinds
                            run
                            [
                                "-rnode"
                                "exec"
                            ])
                        (isEqualTo (Ok "exec"))
            )
        ]
    )
