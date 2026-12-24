module EasyBuild.Cli.Tests.Cli

open EasyBuild.Cli
open Scriptorium.Nib.Assertion
open type Scriptorium.Quill.Test

type Globals =
    {
        Verbosity: int
        Directory: string option
    }

type TestTarget =
    | JavaScript of watch: bool
    | DotNet of projects: string list

type Root =
    | Build of project: string
    | Test of TestTarget
    | Run of script: string * arguments: string list
    | Clean

let globals =
    args {
        let! verbosity = Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.count

        and! directory =
            CliOption.create "--directory" Value.directory
            |> CliOption.withShort 'C'
            |> CliOption.optional

        return
            {
                Verbosity = verbosity
                Directory = directory
            }
    }

let build =
    Argument.create "<PROJECT>" Value.file
    |> Argument.required
    |> Command.create "build"
    |> Command.withAlias "b"

let javascript =
    Flag.create "--watch"
    |> Flag.withShort 'w'
    |> Flag.bool
    |> Command.create "javascript"
    |> Command.withAlias "js"
    |> Command.map JavaScript

let testGroup =
    Command.group
        "test"
        [
            javascript

            Argument.create "<PROJECTS>" Value.file
            |> Argument.many
            |> Command.create "dotnet"
            |> Command.map DotNet
        ]

let run =
    args {
        let! script = Argument.create "<SCRIPT>" Value.file |> Argument.required
        and! arguments = Args.rest "<ARGUMENTS>"
        return script, arguments
    }
    |> Command.create "run"
    |> Command.stopParsingAtFirstPositional

let cli =
    Cli.create "my-app"
    |> Cli.withVersion "1.2.3"
    |> Cli.withCommands
        [
            build |> Command.map Build
            testGroup |> Command.map Test
            run |> Command.map Run
            Command.create "clean" (Args.succeed Clean) |> Command.hidden
        ]
    |> Cli.withGlobals globals

let noEnvironment (_: string) : string option = None

let parse arguments = Cli.parse noEnvironment arguments cli

let parsed arguments =
    match parse arguments with
    | Ok(CliResult.Parsed(globals, command, _)) -> globals, command
    | other -> failwith $"expected a parsed command but got %A{other}"

let errorKinds arguments =
    match parse arguments with
    | Error errors -> errors |> List.map _.Kind
    | other -> failwith $"expected errors but got %A{other}"

let noGlobals =
    {
        Verbosity = 0
        Directory = None
    }

let tests =
    testList (
        "Cli",
        [
            test (
                "a command is selected by its name or its alias",
                fun _ ->
                    assertThat
                        (parsed
                            [
                                "build"
                                "app.fsproj"
                            ])
                        (isEqualTo (noGlobals, Build "app.fsproj"))

                    assertThat
                        (parsed
                            [
                                "b"
                                "app.fsproj"
                            ])
                        (isEqualTo (noGlobals, Build "app.fsproj"))
            )

            test (
                "a nested command is selected through its group",
                fun _ ->
                    assertThat
                        (parsed
                            [
                                "test"
                                "js"
                                "-w"
                            ])
                        (isEqualTo (noGlobals, Test(JavaScript true)))

                    assertThat
                        (parsed
                            [
                                "test"
                                "dotnet"
                                "a.fsproj"
                                "b.fsproj"
                            ])
                        (isEqualTo (
                            noGlobals,
                            Test(
                                DotNet
                                    [
                                        "a.fsproj"
                                        "b.fsproj"
                                    ]
                            )
                        ))
            )

            test (
                "global options are accepted before and after the command",
                fun _ ->
                    assertThat
                        (parsed
                            [
                                "-v"
                                "-C"
                                "src"
                                "build"
                                "app.fsproj"
                                "-v"
                            ])
                        (isEqualTo (
                            {
                                Verbosity = 2
                                Directory = Some "src"
                            },
                            Build "app.fsproj"
                        ))
            )

            test (
                "a global short flag can be bundled with a command option",
                fun _ ->
                    assertThat
                        (parsed
                            [
                                "test"
                                "js"
                                "-vw"
                            ])
                        (isEqualTo (
                            { noGlobals with
                                Verbosity = 1
                            },
                            Test(JavaScript true)
                        ))
            )

            test (
                "no arguments shows the root help",
                fun _ ->
                    assertThat (parse []) (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Short))))
            )

            test (
                "a group without a subcommand shows its help",
                fun _ ->
                    assertThat
                        (parse [ "test" ])
                        (isEqualTo (Ok(CliResult.ShowHelp([ "test" ], HelpDetail.Short))))
            )

            test (
                "a group with a default subcommand runs it",
                fun _ ->
                    let withDefault =
                        Cli.create "my-app"
                        |> Cli.withCommands
                            [ Command.group "test" [ javascript |> Command.asDefault ] ]

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "test"
                                "-w"
                            ]
                            withDefault)
                        (isEqualTo (Ok(CliResult.Parsed((), JavaScript true, []))))
            )

            test (
                "a default command at the top level runs when no command is given",
                fun _ ->
                    let withDefault =
                        Cli.create "fable"
                        |> Cli.withCommands
                            [
                                javascript |> Command.asDefault
                                Command.create "clean" (Args.succeed (JavaScript false))
                            ]

                    let parse arguments =
                        Cli.parse noEnvironment arguments withDefault

                    assertThat
                        (parse [])
                        (isEqualTo (Ok(CliResult.Parsed((), JavaScript false, []))))

                    assertThat
                        (parse [ "--watch" ])
                        (isEqualTo (Ok(CliResult.Parsed((), JavaScript true, []))))

                    assertThat
                        (parse [ "clean" ])
                        (isEqualTo (Ok(CliResult.Parsed((), JavaScript false, []))))

                    assertThat
                        (parse [ "--help" ])
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Long))))
            )

            test (
                "-h and --help show the help of the command they follow",
                fun _ ->
                    assertThat
                        (parse [ "--help" ])
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Long))))

                    assertThat
                        (parse
                            [
                                "test"
                                "-h"
                            ])
                        (isEqualTo (Ok(CliResult.ShowHelp([ "test" ], HelpDetail.Short))))

                    assertThat
                        (parse
                            [
                                "test"
                                "js"
                                "--help"
                            ])
                        (isEqualTo (
                            Ok(
                                CliResult.ShowHelp(
                                    [
                                        "test"
                                        "javascript"
                                    ],
                                    HelpDetail.Long
                                )
                            )
                        ))

                    assertThat
                        (parse
                            [
                                "build"
                                "x"
                                "-h"
                            ])
                        (isEqualTo (Ok(CliResult.ShowHelp([ "build" ], HelpDetail.Short))))

                    assertThat
                        (parse [ "-vh" ])
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Short))))

                    assertThat
                        (parse [ "-hv" ])
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Short))))

                    assertThat
                        (parse [ "-hCout" ])
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Short))))

                    assertThat
                        (parse
                            [
                                "test"
                                "js"
                                "-hw"
                            ])
                        (isEqualTo (
                            Ok(
                                CliResult.ShowHelp(
                                    [
                                        "test"
                                        "javascript"
                                    ],
                                    HelpDetail.Short
                                )
                            )
                        ))
            )

            test (
                "-h bundled with a command option before the command name shows the command help",
                fun _ ->
                    let javascriptHelp =
                        Ok(
                            CliResult.ShowHelp(
                                [
                                    "test"
                                    "javascript"
                                ],
                                HelpDetail.Short
                            )
                        )

                    assertThat
                        (parse
                            [
                                "-hw"
                                "test"
                                "js"
                            ])
                        (isEqualTo javascriptHelp)

                    assertThat
                        (parse
                            [
                                "-wh"
                                "test"
                                "js"
                            ])
                        (isEqualTo javascriptHelp)
            )

            test (
                "help after the command name wins over a command option written before it",
                fun _ ->
                    let serve =
                        args {
                            let! _ =
                                CliOption.create "--port" Value.int
                                |> CliOption.withShort 'p'
                                |> CliOption.optional

                            and! _ =
                                Flag.create "--exec" |> Flag.withShort 'x' |> Flag.rest "<COMMAND>"

                            return ()
                        }

                    let withServe =
                        Cli.create "app" |> Cli.withCommands [ Command.create "serve" serve ]

                    let parseServe arguments =
                        Cli.parse noEnvironment arguments withServe

                    assertThat
                        (parseServe
                            [
                                "--port"
                                "serve"
                                "-h"
                            ])
                        (isEqualTo (Ok(CliResult.ShowHelp([ "serve" ], HelpDetail.Short))))

                    assertThat
                        (parseServe
                            [
                                "-p"
                                "serve"
                                "--help"
                            ])
                        (isEqualTo (Ok(CliResult.ShowHelp([ "serve" ], HelpDetail.Long))))

                    assertThat
                        (parseServe
                            [
                                "-x"
                                "serve"
                                "-h"
                            ])
                        (isEqualTo (Ok(CliResult.ShowHelp([ "serve" ], HelpDetail.Short))))
            )

            test (
                "-h bundled after a rest flag shows help",
                fun _ ->
                    let withRest =
                        Cli.create "app"
                        |> Cli.withArgs (
                            Flag.create "--exec"
                            |> Flag.withShort 'x'
                            |> Flag.rest "<COMMAND>"
                            |> Args.map ignore
                        )

                    assertThat
                        (Cli.parse noEnvironment [ "-xh" ] withRest)
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Short))))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "-xh"
                                "node"
                            ]
                            withRest)
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Short))))

                    match
                        Cli.parse
                            noEnvironment
                            [
                                "-x"
                                "-h"
                            ]
                            withRest
                    with
                    | Ok(CliResult.Parsed _) -> ()
                    | other -> failwith $"expected -h to be forwarded but got %A{other}"
            )

            test (
                "-h bundled with unknown characters reports them without showing help",
                fun _ ->
                    assertThat
                        (errorKinds [ "-xh" ])
                        (isEqualTo [ CliErrorKind.UnknownOption("-x", None) ])

                    assertThat
                        (errorKinds [ "-hfoo" ])
                        (isEqualTo
                            [
                                CliErrorKind.UnknownOption("-f", None)
                                CliErrorKind.UnknownOption("-o", None)
                                CliErrorKind.UnknownOption("-o", None)
                            ])

                    assertThat
                        (errorKinds
                            [
                                "build"
                                "app.fsproj"
                                "-hfoo"
                            ])
                        (isEqualTo
                            [
                                CliErrorKind.UnknownOption("-f", None)
                                CliErrorKind.UnknownOption("-o", None)
                                CliErrorKind.UnknownOption("-o", None)
                            ])
            )

            test (
                "a short option outside the BMP is reported once",
                fun _ ->
                    assertThat
                        (errorKinds [ "-\U0001F600" ])
                        (isEqualTo [ CliErrorKind.UnknownOption("-\U0001F600", None) ])

                    assertThat
                        (errorKinds [ "-h\U0001F600x" ])
                        (isEqualTo
                            [
                                CliErrorKind.UnknownOption("-\U0001F600", None)
                                CliErrorKind.UnknownOption("-x", None)
                            ])
            )

            test (
                "--help after -- is a value",
                fun _ ->
                    assertThat
                        (parsed
                            [
                                "build"
                                "--"
                                "--help"
                            ])
                        (isEqualTo (noGlobals, Build "--help"))
            )

            test (
                "a command that stops at the first positional passes the rest through, including --help",
                fun _ ->
                    assertThat
                        (parsed
                            [
                                "run"
                                "build.fsx"
                                "--target"
                                "--help"
                            ])
                        (isEqualTo (
                            noGlobals,
                            Run(
                                "build.fsx",
                                [
                                    "--target"
                                    "--help"
                                ]
                            )
                        ))

                    assertThat
                        (parse
                            [
                                "run"
                                "--help"
                            ])
                        (isEqualTo (Ok(CliResult.ShowHelp([ "run" ], HelpDetail.Long))))
            )

            test (
                "--version shows the version",
                fun _ ->
                    assertThat
                        (parse [ "--version" ])
                        (isEqualTo (Ok(CliResult.ShowVersion "1.2.3")))
            )

            test (
                "an unknown command suggests a close visible name",
                fun _ ->
                    assertThat
                        (parse [ "tset" ])
                        (isEqualTo (
                            Error
                                [
                                    CliError.create
                                        (CliErrorKind.UnknownCommand("tset", Some "test"))
                                        (Some(Source.CommandLine 0))
                                ]
                        ))
            )

            test (
                "a hidden command runs but is never suggested",
                fun _ ->
                    assertThat (parsed [ "clean" ]) (isEqualTo (noGlobals, Clean))

                    assertThat
                        (errorKinds [ "claen" ])
                        (isEqualTo [ CliErrorKind.UnknownCommand("claen", None) ])
            )

            test (
                "errors are sorted by their position on the command line",
                fun _ ->
                    assertThat
                        (errorKinds
                            [
                                "build"
                                "--verbsoe=1"
                                "a"
                                "b"
                            ])
                        (isEqualTo
                            [
                                CliErrorKind.UnknownOption("--verbsoe", Some "--verbose")
                                CliErrorKind.UnexpectedArgument "b"
                            ])
            )

            test (
                "an unknown option hides the errors that depend on the value after it",
                fun _ ->
                    assertThat
                        (errorKinds
                            [
                                "build"
                                "--verbsoe"
                                "a"
                                "b"
                            ])
                        (isEqualTo [ CliErrorKind.UnknownOption("--verbsoe", Some "--verbose") ])

                    assertThat
                        (errorKinds
                            [
                                "build"
                                "-x"
                                "a"
                                "b"
                            ])
                        (isEqualTo [ CliErrorKind.UnknownOption("-x", None) ])
            )

            test (
                "an unknown option keeps the errors that do not depend on the value after it",
                fun _ ->
                    assertThat
                        (errorKinds
                            [
                                "build"
                                "--nope"
                                "a"
                                "b"
                                "c"
                            ])
                        (isEqualTo
                            [
                                CliErrorKind.UnknownOption("--nope", None)
                                CliErrorKind.UnexpectedArgument "c"
                            ])

                    assertThat
                        (errorKinds
                            [
                                "build"
                                "--nope"
                                "--verbose"
                                "a"
                                "b"
                            ])
                        (isEqualTo
                            [
                                CliErrorKind.UnknownOption("--nope", None)
                                CliErrorKind.UnexpectedArgument "b"
                            ])
            )

            test (
                "a misspelled --version gets a suggestion where --version works",
                fun _ ->
                    assertThat
                        (errorKinds [ "--verison" ])
                        (isEqualTo [ CliErrorKind.UnknownOption("--verison", Some "--version") ])

                    assertThat
                        (errorKinds
                            [
                                "build"
                                "app.fsproj"
                                "--verison"
                            ])
                        (isEqualTo [ CliErrorKind.UnknownOption("--verison", None) ])
            )

            test (
                "an unknown option hides the invalid value of an argument after it",
                fun _ ->
                    let deploy =
                        Cli.create "deploy"
                        |> Cli.withArgs (
                            args {
                                let! environment =
                                    Argument.create "<ENVIRONMENT>" (Value.choice [ "staging", 1 ])
                                    |> Argument.required

                                and! region = CliOption.create "--region" Value.string
                                return environment, region
                            }
                        )

                    let kinds arguments =
                        Cli.parse noEnvironment arguments deploy
                        |> Result.map ignore
                        |> Result.mapError (List.map _.Kind)

                    assertThat
                        (kinds
                            [
                                "--regin"
                                "x"
                                "staging"
                            ])
                        (isEqualTo (
                            Error [ CliErrorKind.UnknownOption("--regin", Some "--region") ]
                        ))

                    assertThat
                        (kinds
                            [
                                "stagin"
                                "--regin"
                                "x"
                            ])
                        (isEqualTo (
                            Error
                                [
                                    CliErrorKind.InvalidValue(
                                        "<ENVIRONMENT>",
                                        "'stagin' is not one of: staging; did you mean 'staging'?"
                                    )
                                    CliErrorKind.UnknownOption("--regin", Some "--region")
                                ]
                        ))
            )

            test (
                "completion prints the script for a shell",
                fun _ ->
                    assertThat
                        (parse
                            [
                                "completion"
                                "bash"
                            ])
                        (isEqualTo (Ok(CliResult.ShowCompletionScript(Shell.Bash, "my-app"))))

                    assertThat
                        (parse
                            [
                                "completion"
                                "fish"
                                "--as"
                                "./build.sh"
                            ])
                        (isEqualTo (Ok(CliResult.ShowCompletionScript(Shell.Fish, "./build.sh"))))

                    assertThat
                        (parse
                            [
                                "completion"
                                "pwsh"
                            ])
                        (isEqualTo (Ok(CliResult.ShowCompletionScript(Shell.PowerShell, "my-app"))))
            )

            test (
                "completion needs a shell",
                fun _ ->
                    assertThat
                        (errorKinds [ "completion" ])
                        (isEqualTo [ CliErrorKind.MissingRequiredArgument "<SHELL>" ])
            )

            test (
                "completion rejects an unknown shell",
                fun _ ->
                    assertThat
                        (errorKinds
                            [
                                "completion"
                                "tcsh"
                            ])
                        (isEqualTo
                            [
                                CliErrorKind.InvalidValue(
                                    "<SHELL>",
                                    "'tcsh' is not one of: bash, zsh, fish, pwsh"
                                )
                            ])
            )

            test (
                "completion rejects an unexpected argument",
                fun _ ->
                    assertThat
                        (errorKinds
                            [
                                "completion"
                                "bash"
                                "extra"
                            ])
                        (isEqualTo [ CliErrorKind.UnexpectedArgument "extra" ])
            )

            test (
                "completion rejects a blank name or a name with a space for --as",
                fun _ ->
                    assertThat
                        (errorKinds
                            [
                                "completion"
                                "bash"
                                "--as"
                                "dotnet fable"
                            ])
                        (isEqualTo
                            [
                                CliErrorKind.InvalidValue(
                                    "--as",
                                    "'dotnet fable' is invalid, a name is not blank and contains no space"
                                )
                            ])

                    assertThat
                        (errorKinds
                            [
                                "completion"
                                "fish"
                                "--as="
                            ])
                        (isEqualTo
                            [
                                CliErrorKind.InvalidValue(
                                    "--as",
                                    "'' is invalid, a name is not blank and contains no space"
                                )
                            ])
            )

            test (
                "completion needs --as when the CLI name has a space",
                fun _ ->
                    let spaced = Cli.create "dotnet fable" |> Cli.withArgs (Args.succeed ())

                    assertThat (Cli.verify spaced) (isEqualTo [])

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "completion"
                                "bash"
                            ]
                            spaced
                         |> Result.mapError (List.map _.Kind))
                        (isEqualTo (
                            Error
                                [ CliErrorKind.MissingRequiredOption("--as", "<NAME>", None, None) ]
                        ))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "completion"
                                "bash"
                                "--as"
                                "fable"
                            ]
                            spaced)
                        (isEqualTo (Ok(CliResult.ShowCompletionScript(Shell.Bash, "fable"))))

                    let help = Help.page spaced HelpDetail.Long [ "completion" ] |> Help.render

                    assertThat (help.Contains "Install:") isFalse
            )

            test (
                "the install commands of completion are not wrapped",
                fun _ ->
                    let help =
                        Help.page (Cli.create "./build.sh") HelpDetail.Long [ "completion" ]
                        |> Help.renderWith TextStyle.plain (Some 60)

                    assertThat
                        (help.Contains
                            "  bash  mkdir -p ~/.local/share/bash-completion && ./build.sh completion bash > ~/.local/share/bash-completion/build.sh.bash\n")
                        isTrue

                    assertThat (help.Contains "Shell to print the completion script for\n") isTrue
            )

            test (
                "completion is built in for a CLI without commands",
                fun _ ->
                    let single =
                        Cli.create "my-tool"
                        |> Cli.withArgs (Argument.create "<FILE>" Value.file |> Argument.required)

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "completion"
                                "zsh"
                            ]
                            single)
                        (isEqualTo (Ok(CliResult.ShowCompletionScript(Shell.Zsh, "my-tool"))))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "--"
                                "completion"
                            ]
                            single)
                        (isEqualTo (Ok(CliResult.Parsed((), "completion", []))))
            )

            test (
                "__complete returns the words to complete",
                fun _ ->
                    assertThat
                        (parse
                            [
                                "__complete"
                                "test"
                                ""
                            ])
                        (isEqualTo (
                            Ok(
                                CliResult.Complete
                                    [
                                        "test"
                                        ""
                                    ]
                            )
                        ))
            )

            test (
                "a CLI without commands parses its own arguments",
                fun _ ->
                    let single =
                        Cli.create "my-tool"
                        |> Cli.withArgs (Argument.create "<FILE>" Value.file |> Argument.required)

                    assertThat
                        (Cli.parse noEnvironment [ "input.txt" ] single)
                        (isEqualTo (Ok(CliResult.Parsed((), "input.txt", []))))

                    assertThat
                        (Cli.parse noEnvironment [ "-h" ] single)
                        (isEqualTo (Ok(CliResult.ShowHelp([], HelpDetail.Short))))

                    assertThat
                        (Cli.parse noEnvironment [] single |> Result.mapError (List.map _.Kind))
                        (isEqualTo (Error [ CliErrorKind.MissingRequiredArgument "<FILE>" ]))
            )

            test (
                "parse accepts string list, string array and string seq",
                fun _ ->
                    let expected = Ok(CliResult.Parsed(noGlobals, Build "app.fsproj", []))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "build"
                                "app.fsproj"
                            ]
                            cli)
                        (isEqualTo expected)

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [|
                                "build"
                                "app.fsproj"
                            |]
                            cli)
                        (isEqualTo expected)

                    assertThat
                        (Cli.parse
                            noEnvironment
                            (seq {
                                "build"
                                "app.fsproj"
                            })
                            cli)
                        (isEqualTo expected)
            )

            test (
                "Argument.defaultTo parses a positional value or falls back to its default",
                fun _ ->
                    let app =
                        Cli.create "build"
                        |> Cli.withArgs (
                            Argument.create "<CONFIG>" Value.string |> Argument.defaultTo "debug"
                        )

                    assertThat
                        (Cli.parse noEnvironment [] app)
                        (isEqualTo (Ok(CliResult.Parsed((), "debug", []))))

                    assertThat
                        (Cli.parse noEnvironment [ "release" ] app)
                        (isEqualTo (Ok(CliResult.Parsed((), "release", []))))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "release"
                                "extra"
                            ]
                            app
                         |> Result.mapError (List.map _.Kind))
                        (isEqualTo (Error [ CliErrorKind.UnexpectedArgument "extra" ]))
            )

            test (
                "Argument.atLeastOne parses one or more trailing positional arguments",
                fun _ ->
                    let app =
                        Cli.create "copy"
                        |> Cli.withArgs (
                            args {
                                let! target =
                                    Argument.create "<TARGET>" Value.directory |> Argument.required

                                and! files =
                                    Argument.create "<FILES>" Value.file |> Argument.atLeastOne

                                return target, files
                            }
                        )

                    assertThat
                        (Cli.parse noEnvironment [ "dist" ] app |> Result.mapError (List.map _.Kind))
                        (isEqualTo (Error [ CliErrorKind.MissingRequiredArgument "<FILES>" ]))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "dist"
                                "a.txt"
                                "b.txt"
                            ]
                            app)
                        (isEqualTo (
                            Ok(
                                CliResult.Parsed(
                                    (),
                                    ("dist",
                                     [
                                         "a.txt"
                                         "b.txt"
                                     ]),
                                    []
                                )
                            )
                        ))
            )

            test (
                "CliOption.atLeastOne requires at least one value and accepts repeats or environment fallback",
                fun _ ->
                    let app =
                        Cli.create "compile"
                        |> Cli.withArgs (
                            CliOption.create
                                "--define"
                                (Value.string |> Value.withPlaceholder "<SYMBOL>")
                            |> CliOption.withShort 'D'
                            |> CliOption.withEnvironmentVariable "DEFINES"
                            |> CliOption.atLeastOne
                        )

                    assertThat
                        (Cli.parse noEnvironment [] app |> Result.mapError (List.map _.Kind))
                        (isEqualTo (
                            Error
                                [
                                    CliErrorKind.MissingRequiredOption(
                                        "--define",
                                        "<SYMBOL>",
                                        Some "DEFINES",
                                        None
                                    )
                                ]
                        ))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "--define"
                                "DEBUG"
                                "-D"
                                "TRACE"
                            ]
                            app)
                        (isEqualTo (
                            Ok(
                                CliResult.Parsed(
                                    (),
                                    [
                                        "DEBUG"
                                        "TRACE"
                                    ],
                                    []
                                )
                            )
                        ))

                    assertThat
                        (Cli.parse
                            (function
                            | "DEFINES" -> Some "RELEASE"
                            | _ -> None)
                            []
                            app)
                        (isEqualTo (Ok(CliResult.Parsed((), [ "RELEASE" ], []))))

                    assertThat
                        (Cli.parse noEnvironment [ "--define" ] app
                         |> Result.mapError (List.map _.Kind))
                        (isEqualTo (
                            Error [ CliErrorKind.MissingOptionValue("--define", "<SYMBOL>") ]
                        ))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "--defien"
                                "DEBUG"
                            ]
                            app
                         |> Result.mapError (List.map _.Kind))
                        (isEqualTo (
                            Error [ CliErrorKind.UnknownOption("--defien", Some "--define") ]
                        ))
            )

            test (
                "CliOption.withPlaceholder updates MissingRequiredOption and misplaced MissingOptionValue",
                fun _ ->
                    let server =
                        Cli.create "server"
                        |> Cli.withCommands
                            [
                                CliOption.create "--port" Value.int
                                |> CliOption.withPlaceholder "<PORT>"
                                |> CliOption.required
                                |> Command.create "start"
                            ]

                    assertThat
                        (Cli.parse noEnvironment [ "start" ] server
                         |> Result.mapError (List.map _.Kind))
                        (isEqualTo (
                            Error
                                [
                                    CliErrorKind.MissingRequiredOption(
                                        "--port",
                                        "<PORT>",
                                        None,
                                        None
                                    )
                                ]
                        ))

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "--port"
                                "start"
                            ]
                            server
                         |> Result.mapError (List.map _.Kind))
                        (isEqualTo (Error [ CliErrorKind.MissingOptionValue("--port", "<PORT>") ]))
            )

            test (
                "hidden options and flags parse normally and are never suggested",
                fun _ ->
                    let app =
                        Cli.create "app"
                        |> Cli.withArgs (
                            args {
                                let! secret =
                                    CliOption.create "--secret" Value.string
                                    |> CliOption.hidden
                                    |> CliOption.optional

                                and! trace = Flag.create "--trace" |> Flag.hidden |> Flag.bool
                                return secret, trace
                            }
                        )

                    assertThat
                        (Cli.parse
                            noEnvironment
                            [
                                "--secret"
                                "xyz"
                                "--trace"
                            ]
                            app)
                        (isEqualTo (Ok(CliResult.Parsed((), (Some "xyz", true), []))))

                    assertThat
                        (Cli.parse noEnvironment [ "--trcae" ] app
                         |> Result.mapError (List.map _.Kind))
                        (isEqualTo (Error [ CliErrorKind.UnknownOption("--trcae", None) ]))
            )

            test (
                "a missing alternative names the hidden options only when all the alternatives are hidden",
                fun _ ->
                    let option name = CliOption.create name Value.string

                    let kinds (alternatives: Args<string> list) arguments =
                        Cli.create "app"
                        |> Cli.withArgs (Args.oneOf alternatives)
                        |> Cli.parse noEnvironment arguments
                        |> Result.mapError (List.map _.Kind)

                    let json = option "--json" |> CliOption.required
                    let legacy = option "--legacy" |> CliOption.hidden |> CliOption.required
                    let old = option "--old" |> CliOption.hidden |> CliOption.required

                    let nested =
                        Args.oneOf
                            [
                                option "--xml" |> CliOption.required
                                old
                            ]
                        |> Args.withHeading "Other formats"

                    assertThat
                        (kinds
                            [
                                json
                                legacy
                            ]
                            [])
                        (isEqualTo (Error [ CliErrorKind.MissingAlternative [ "--json" ] ]))

                    assertThat
                        (kinds
                            [
                                json
                                nested
                            ]
                            [])
                        (isEqualTo (
                            Error
                                [
                                    CliErrorKind.MissingAlternative
                                        [
                                            "--json"
                                            "--xml"
                                        ]
                                ]
                        ))

                    assertThat
                        (kinds
                            [
                                legacy
                                old
                            ]
                            [])
                        (isEqualTo (
                            Error
                                [
                                    CliErrorKind.MissingAlternative
                                        [
                                            "--legacy"
                                            "--old"
                                        ]
                                ]
                        ))

                    assertThat
                        (kinds
                            [
                                json
                                legacy
                            ]
                            [
                                "--json"
                                "a"
                                "--legacy"
                                "b"
                            ])
                        (isEqualTo (
                            Error [ CliErrorKind.ConflictingAlternatives("--json", "--legacy") ]
                        ))

                    assertThat
                        (kinds
                            [
                                json
                                legacy
                            ]
                            [ "--legacy" ])
                        (isEqualTo (
                            Error [ CliErrorKind.MissingOptionValue("--legacy", "<VALUE>") ]
                        ))
            )

            test (
                "an alternative of several options is named by the options on the command line",
                fun _ ->
                    let messages arguments =
                        Cli.create "app"
                        |> Cli.withArgs (
                            Args.oneOf
                                [
                                    Args.map2
                                        (fun _ _ -> ())
                                        (CliOption.create "--url" Value.string |> CliOption.required)
                                        (CliOption.create "--branch" Value.string
                                         |> CliOption.optional)
                                    |> Args.withHeading "Remote"
                                    CliOption.create "--file" Value.file
                                    |> CliOption.required
                                    |> Args.map ignore
                                ]
                        )
                        |> Cli.parse noEnvironment arguments
                        |> Result.mapError (List.map CliError.message)

                    assertThat
                        (messages
                            [
                                "--file"
                                "f"
                                "--branch"
                                "b"
                            ])
                        (isEqualTo (Error [ "--branch cannot be used with --file" ]))

                    assertThat
                        (messages [])
                        (isEqualTo (Error [ "expected one of: --url, --file" ]))
            )
        ]
    )
