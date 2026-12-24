module EasyBuild.Cli.Tests.Completion

open EasyBuild.Cli
open Scriptorium.Nib.Assertion
open EasyBuild.Cli.Tests.Snapshots
open type Scriptorium.Quill.Test

type Target =
    | Runtime of string
    | Portable

type Root =
    | Build of string * string
    | Test of watch: bool
    | Publish of Target
    | Clean

let configuration =
    CliOption.create
        "--configuration"
        (Value.choice
            [
                "debug", "debug"
                "release", "release"
            ])
    |> CliOption.withShort 'c'
    |> CliOption.withHelp "Build configuration"
    |> CliOption.defaultTo "debug"

let cli =
    Cli.create "my-app"
    |> Cli.withCommands
        [
            args {
                let! project = Argument.create "<PROJECT>" Value.file |> Argument.required
                and! configuration = configuration
                return project, configuration
            }
            |> Command.create "build"
            |> Command.withHelp "Build the project"
            |> Command.map Build

            Command.group
                "test"
                [
                    Flag.create "--watch"
                    |> Flag.withHelp "Re-run on change"
                    |> Flag.bool
                    |> Command.create "javascript"
                    |> Command.withHelp "Run the JavaScript tests"
                ]
            |> Command.withHelp "Run the tests"
            |> Command.map Test

            Args.oneOf
                [
                    CliOption.create
                        "--runtime"
                        (Value.string
                         |> Value.withCompletion (fun _ ->
                             [
                                 "linux-x64"
                                 "win-x64"
                             ]
                         ))
                    |> CliOption.required
                    |> Args.map Runtime

                    Flag.create "--portable" |> Flag.bool |> Args.map (fun _ -> Portable)
                ]
            |> Command.create "publish"
            |> Command.withHelp "Publish the application"
            |> Command.map Publish

            Command.create "clean" (Args.succeed Clean) |> Command.hidden
        ]
    |> Cli.withGlobals (Flag.create "--verbose" |> Flag.withHelp "More output" |> Flag.count)

let labels (result: CompletionResult) = result.Candidates |> List.map _.Label

let complete words = Completion.complete cli words

let tests =
    testList (
        "Completion",
        [
            test (
                "the root offers the visible commands and the completion command",
                fun _ ->
                    assertThat
                        (complete [ "" ] |> labels)
                        (isEqualTo
                            [
                                "build"
                                "test"
                                "publish"
                                "completion"
                            ])
            )

            test (
                "commands are filtered by the typed prefix and keep their description",
                fun _ ->
                    assertThat
                        (complete [ "te" ]).Candidates
                        (isEqualTo
                            [
                                {
                                    Label = "test"
                                    Description = "Run the tests"
                                }
                            ])
            )

            test (
                "a candidate shows only the first paragraph of a long help, on one line",
                fun _ ->
                    let multiline =
                        Cli.create "my-app"
                        |> Cli.withCommands
                            [
                                Command.create "build" (Args.succeed ())
                                |> Command.withHelp
                                    "Build the project\nand its tests\n\nThe output goes to dist."
                            ]

                    assertThat
                        (Completion.complete multiline [ "b" ]).Candidates
                        (isEqualTo
                            [
                                {
                                    Label = "build"
                                    Description = "Build the project and its tests"
                                }
                            ])
            )

            test (
                "a value completer gives candidates with their descriptions",
                fun _ ->
                    let regions =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            CliOption.create
                                "--region"
                                (Value.string
                                 |> Value.withCompletionCandidates (fun _ ->
                                     [
                                         {
                                             Label = "eu-west"
                                             Description = "Ireland\tand around"
                                         }
                                         {
                                             Label = "us-east"
                                             Description = null
                                         }
                                     ]
                                 ))
                            |> CliOption.optional
                        )

                    assertThat
                        (Completion.complete
                            regions
                            [
                                "--region"
                                ""
                            ])
                            .Candidates
                        (isEqualTo
                            [
                                {
                                    Label = "eu-west"
                                    Description = "Ireland and around"
                                }
                                {
                                    Label = "us-east"
                                    Description = ""
                                }
                            ])
            )

            test (
                "a choice with a control character is not offered",
                fun _ ->
                    let colors =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            CliOption.create
                                "--color"
                                (Value.choice
                                    [
                                        "red\tx", 1
                                        "blue", 2
                                    ])
                            |> CliOption.optional
                        )

                    assertThat
                        (Completion.answer
                            colors
                            [
                                "--color"
                                ""
                            ])
                        (isEqualTo "blue\n:nofiles")
            )

            test (
                "a suggestion with a control character is not offered",
                fun _ ->
                    let names =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            CliOption.create
                                "--name"
                                (Value.string
                                 |> Value.withCompletion (fun _ ->
                                     [
                                         "a\u001b[31mb"
                                         "ok"
                                     ]
                                 ))
                            |> CliOption.optional
                        )

                    assertThat
                        (Completion.answer
                            names
                            [
                                "--name"
                                ""
                            ])
                        (isEqualTo "ok\n:nofiles")
            )

            test (
                "a value whose suggestions all have a control character still completes paths",
                fun _ ->
                    let inputs =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            CliOption.create
                                "--inputs"
                                (Value.list ',' Value.file
                                 |> Value.withCompletion (fun _ -> [ "bad\tname" ]))
                            |> CliOption.optional
                        )

                    let result =
                        Completion.complete
                            inputs
                            [
                                "--inputs"
                                ""
                            ]

                    assertThat result.Candidates (isEqualTo [])
                    assertThat result.Directive (isEqualTo CompletionDirective.Files)
            )

            test (
                "each control character of a description is a space",
                fun _ ->
                    let names =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            CliOption.create
                                "--name"
                                (Value.string
                                 |> Value.withCompletionCandidates (fun _ ->
                                     [
                                         {
                                             Label = "ok"
                                             Description = "x\u000bz\u001b[0m"
                                         }
                                     ]
                                 ))
                            |> CliOption.optional
                        )

                    assertThat
                        (Completion.answer
                            names
                            [
                                ":fish"
                                "--name"
                                ""
                            ])
                        (isEqualTo ":nofiles\n\n\n\nok\tx z [0m")
            )

            test (
                "a command with nothing else to complete offers its options without a dash",
                fun _ ->
                    assertThat
                        (complete
                            [
                                "test"
                                "javascript"
                                ""
                            ]
                         |> labels)
                        (isEqualTo
                            [
                                "--verbose"
                                "--watch"
                                "--help"
                            ])

                    assertThat
                        (complete
                            [
                                "build"
                                "app.fsproj"
                                ""
                            ]
                         |> labels
                         |> List.contains "--configuration")
                        isTrue
            )

            test (
                "a command that expects an argument offers the argument, not its options",
                fun _ ->
                    let result =
                        complete
                            [
                                "build"
                                ""
                            ]

                    assertThat result.Candidates (isEqualTo [])
                    assertThat result.Directive (isEqualTo CompletionDirective.Files)
            )

            test (
                "a group offers its subcommands",
                fun _ ->
                    assertThat
                        (complete
                            [
                                "test"
                                ""
                            ]
                         |> labels)
                        (isEqualTo [ "javascript" ])
            )

            test (
                "a dash at the root offers the global options and the built-in options",
                fun _ ->
                    assertThat
                        (complete [ "-" ] |> labels)
                        (isEqualTo
                            [
                                "--verbose"
                                "--help"
                            ])
            )

            test (
                "a dash in a command offers its options and the global options",
                fun _ ->
                    assertThat
                        (complete
                            [
                                "build"
                                "--"
                            ]
                         |> labels)
                        (isEqualTo
                            [
                                "--verbose"
                                "--configuration"
                                "--help"
                            ])
            )

            test (
                "an option value completes from its choices",
                fun _ ->
                    let result =
                        complete
                            [
                                "build"
                                "-c"
                                "r"
                            ]

                    assertThat (labels result) (isEqualTo [ "release" ])
                    assertThat result.Directive (isEqualTo CompletionDirective.NoFiles)
            )

            test (
                "an option value completes from its completion function",
                fun _ ->
                    assertThat
                        (complete
                            [
                                "publish"
                                "--runtime"
                                ""
                            ]
                         |> labels)
                        (isEqualTo
                            [
                                "linux-x64"
                                "win-x64"
                            ])
            )

            test (
                "a file argument asks the shell for files",
                fun _ ->
                    let result =
                        complete
                            [
                                "build"
                                ""
                            ]

                    assertThat result.Candidates (isEqualTo [])
                    assertThat result.Directive (isEqualTo CompletionDirective.Files)
            )

            test (
                "an option already given is not offered again",
                fun _ ->
                    assertThat
                        (complete
                            [
                                "build"
                                "-c"
                                "release"
                                "--"
                            ]
                         |> labels)
                        (isEqualTo
                            [
                                "--verbose"
                                "--help"
                            ])
            )

            test (
                "an exclusive alternative hides the others once one is given",
                fun _ ->
                    assertThat
                        (complete
                            [
                                "publish"
                                "--portable"
                                "--"
                            ]
                         |> labels)
                        (isEqualTo
                            [
                                "--verbose"
                                "--help"
                            ])
            )

            test (
                "a hidden command is not offered",
                fun _ -> assertThat (complete [ "cl" ] |> labels) (isEqualTo [])
            )

            test (
                "the completion command offers the shells, then --as",
                fun _ ->
                    assertThat
                        (complete
                            [
                                "completion"
                                ""
                            ]
                         |> labels)
                        (isEqualTo
                            [
                                "bash"
                                "zsh"
                                "fish"
                                "pwsh"
                            ])

                    assertThat
                        (complete
                            [
                                "completion"
                                "bash"
                                "-"
                            ]
                         |> labels)
                        (isEqualTo
                            [
                                "--as"
                                "--help"
                            ])
            )

            test (
                "render prints one candidate per line, then the directive",
                fun context ->
                    let rendered =
                        Completion.render
                            {
                                Candidates =
                                    [
                                        {
                                            Label = "test"
                                            Description = "Run the tests"
                                        }
                                        {
                                            Label = "release"
                                            Description = ""
                                        }
                                    ]
                                Directive = CompletionDirective.Files
                                PathPrefix = ""
                            }

                    snapshot context rendered
            )

            test (
                "render adds the path prefix to the directive",
                fun context ->
                    let rendered =
                        Completion.render
                            {
                                Candidates = []
                                Directive = CompletionDirective.Files
                                PathPrefix = "a.txt,"
                            }

                    snapshot context rendered
            )

            test (
                "a list of files completes the path after the last separator",
                fun _ ->
                    let files =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            CliOption.create "--files" (Value.list ',' Value.file) |> CliOption.many
                        )

                    let result =
                        Completion.complete
                            files
                            [
                                "--files"
                                "a.txt,sr"
                            ]

                    assertThat result.Directive (isEqualTo CompletionDirective.Files)
                    assertThat result.PathPrefix (isEqualTo "a.txt,")

                    let inlineResult = Completion.complete files [ "--files=a.txt,sr" ]
                    assertThat inlineResult.PathPrefix (isEqualTo "--files=a.txt,")
            )

            test (
                "a file value completes paths when its completion function gives no candidates",
                fun _ ->
                    let source =
                        Value.file
                        |> Value.withCompletion (fun typed ->
                            if typed = "x" then
                                [ "xyz" ]
                            else
                                []
                        )

                    let files =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            args {
                                let! input = CliOption.create "--input" source |> CliOption.optional

                                and! inputs =
                                    CliOption.create "--inputs" (Value.list ',' source)
                                    |> CliOption.optional

                                return input, inputs
                            }
                        )

                    for words in
                        [
                            [
                                "--input"
                                "sr"
                            ]
                            [
                                "--inputs"
                                "sr"
                            ]
                            [ "--input=sr" ]
                        ] do
                        let result = Completion.complete files words
                        assertThat result.Candidates (isEqualTo [])
                        assertThat result.Directive (isEqualTo CompletionDirective.Files)

                    assertThat
                        (Completion.complete
                            files
                            [
                                "--input"
                                "x"
                            ]
                         |> labels)
                        (isEqualTo [ "xyz" ])
            )

            test (
                "a key-value pair completes the key, then the value after the separator",
                fun _ ->
                    let mapping =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            CliOption.create
                                "--output"
                                (Value.keyValue
                                    '='
                                    (Value.choice
                                        [
                                            "debug", "debug"
                                            "release", "release"
                                        ])
                                    Value.directory)
                            |> CliOption.many
                        )

                    assertThat
                        (Completion.complete
                            mapping
                            [
                                "--output"
                                "re"
                            ]
                         |> labels)
                        (isEqualTo [ "release=" ])

                    let result =
                        Completion.complete
                            mapping
                            [
                                "--output"
                                "release=bi"
                            ]

                    assertThat result.Candidates (isEqualTo [])
                    assertThat result.Directive (isEqualTo CompletionDirective.Directories)
                    assertThat result.PathPrefix (isEqualTo "release=")
            )

            test (
                "fish registers the base name of a command given as a path",
                fun _ ->
                    let script = Completion.script Shell.Fish "./build.sh"

                    assertThat (script.Contains "complete -c build.sh -k -f") isTrue
            )

            test (
                "a script registers the command name and calls __complete",
                fun context ->
                    for shell in Shell.all do
                        snapshotNamed
                            context
                            (Shell.name shell)
                            (Completion.script shell "./build.sh")
            )

            test (
                "bash gets text that is ready to insert",
                fun context ->
                    let odd =
                        [
                            "two words"
                            "it's"
                            "$(touch file)"
                            "a:b"
                            "back\\slash"
                        ]

                    let cli =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            CliOption.create
                                "--name"
                                (Value.string |> Value.withCompletion (fun _ -> odd))
                            |> CliOption.many
                        )

                    let answer line replaced =
                        Completion.answer
                            cli
                            [
                                ":bash"
                                line
                                replaced
                            ]

                    let check (line, replaced) =
                        snapshotNamed context $"{line} [{replaced}]" (answer line replaced)

                    [
                        "my-app --na", "--na"
                        "my-app --name tw", "tw"
                        "my-app --name two\\ w", "two\\ w"
                        "my-app --name \"tw", "tw"
                        "my-app --name 'two w", "two w"
                        "my-app --name=tw", "tw"
                        "my-app --name=\"tw", "tw"
                        "my-app --name i", "i"
                        "my-app --name \"i", "i"
                        "my-app --name 'i", "i"
                        "my-app --name \\$", "\\$"
                        "my-app --name \"\\$", "\\$"
                        "my-app --name '$", "$"
                        "my-app --name a:", ""
                        "my-app --name a:", "a:"
                        "my-app --name b", "b"
                        "my-app --name \"\" --name  \"x y\" --name tw", "tw"
                    ]
                    |> List.iter check

                    // An unfinished line must not fail.
                    for line in
                        [
                            ""
                            "my-app"
                            "my-app \\"
                            "my-app \"\\"
                        ] do
                        answer line "longer than the line" |> ignore
            )

            test (
                "bash gets the path to complete and the text around it",
                fun context ->
                    let cli =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            CliOption.create "--files" (Value.list ',' Value.file) |> CliOption.many
                        )

                    let answer line replaced =
                        Completion.answer
                            cli
                            [
                                ":bash"
                                line
                                replaced
                            ]

                    snapshot context (answer "my-app --files=a.txt,my\\ f" "a.txt,my\\ f")
            )

            test (
                "each shell gets its own format",
                fun context ->
                    let cli =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            CliOption.create
                                "--name"
                                (Value.list
                                    ','
                                    (Value.choice
                                        [
                                            "a:b", 1
                                            "two words", 2
                                            "it's", 3
                                            "x\\=", 4
                                        ]))
                            |> CliOption.withHelp "A name"
                            |> CliOption.many
                        )

                    let check words =
                        snapshotNamed
                            context
                            (String.concat " " words)
                            (Completion.answer cli words)

                    [
                        [
                            ":zsh"
                            "--na"
                        ]
                        [
                            ":zsh"
                            "--name"
                            "a"
                        ]
                        [
                            ":zsh"
                            "--name"
                            "x"
                        ]
                        [
                            ":fish"
                            "--na"
                        ]
                        [
                            ":fish"
                            "--name"
                            "tw"
                        ]
                        [
                            ":pwsh"
                            "new"
                            "--name"
                            "a:b"
                        ]
                        [
                            ":pwsh"
                            "text"
                            "--na"
                        ]
                        [
                            ":pwsh"
                            "text"
                            "--name"
                            "tw"
                        ]
                        [
                            ":pwsh"
                            "text"
                            "--name"
                            "i"
                        ]
                        [
                            ":pwsh"
                            "list"
                            "--name"
                            "a:b,a"
                        ]
                        [
                            ":pwsh"
                            "list"
                            "--name"
                            "a:b,t"
                        ]
                    ]
                    |> List.iter check

                    for shell in Shell.all do
                        snapshotNamed
                            context
                            $"{Shell.name shell} without words"
                            (Completion.answer cli [ ":" + Shell.name shell ])
            )

            test (
                "a script asks for the format of its shell",
                fun _ ->
                    for shell in Shell.all do
                        assertThat
                            ((Completion.script shell "my-app")
                                .Contains("__complete :" + Shell.name shell))
                            isTrue
            )

            test (
                "Shell.all lists every supported shell with its CLI name",
                fun _ ->
                    assertThat
                        (Shell.all |> List.map Shell.name)
                        (isEqualTo
                            [
                                "bash"
                                "zsh"
                                "fish"
                                "pwsh"
                            ])
            )

            test (
                "the word after an option with an implicit value is not its value",
                fun _ ->
                    let preRelease =
                        Cli.create "release"
                        |> Cli.withGlobals (
                            CliOption.create
                                "--pre-release"
                                (Value.choice
                                    [
                                        "alpha", "alpha"
                                        "beta", "beta"
                                    ])
                            |> CliOption.withImplicitValue "beta"
                            |> CliOption.optional
                        )
                        |> Cli.withCommands [ Command.create "build" (Args.succeed ()) ]

                    assertThat
                        (Completion.complete
                            preRelease
                            [
                                "--pre-release"
                                ""
                            ]
                         |> labels)
                        (isEqualTo
                            [
                                "build"
                                "completion"
                            ])

                    assertThat
                        (Completion.complete preRelease [ "--pre-release=" ] |> labels)
                        (isEqualTo
                            [
                                "--pre-release=alpha"
                                "--pre-release=beta"
                            ])
            )

            test (
                "complete and answer accept string list, string array and string seq",
                fun _ ->
                    let listResult = Completion.complete cli [ "te" ]
                    let arrayResult = Completion.complete cli [| "te" |]
                    let seqResult = Completion.complete cli (seq { "te" })

                    assertThat arrayResult (isEqualTo listResult)
                    assertThat seqResult (isEqualTo listResult)

                    let listAnswer =
                        Completion.answer
                            cli
                            [
                                ":fish"
                                "te"
                            ]

                    let arrayAnswer =
                        Completion.answer
                            cli
                            [|
                                ":fish"
                                "te"
                            |]

                    let mutable enumerations = 0

                    let seqAnswer =
                        Completion.answer
                            cli
                            (seq {
                                enumerations <- enumerations + 1
                                yield ":fish"
                                yield "te"
                            })

                    assertThat arrayAnswer (isEqualTo listAnswer)
                    assertThat seqAnswer (isEqualTo listAnswer)
                    assertThat enumerations (isEqualTo 1)
            )

            test (
                "hidden options and flags are omitted from completion candidates",
                fun _ ->
                    let withHidden =
                        Cli.create "my-app"
                        |> Cli.withGlobals (
                            Flag.create "--trace"
                            |> Flag.withAlias "--debug-trace"
                            |> Flag.withNegation
                            |> Flag.hidden
                            |> Flag.bool
                        )
                        |> Cli.withArgs (
                            args {
                                let! visible =
                                    CliOption.create "--port" Value.int |> CliOption.optional

                                and! secret =
                                    CliOption.create
                                        "--secret"
                                        (Value.choice
                                            [
                                                "alpha", "alpha"
                                                "beta", "beta"
                                            ])
                                    |> CliOption.withAlias "--token"
                                    |> CliOption.hidden
                                    |> CliOption.optional

                                return visible, secret
                            }
                        )

                    assertThat
                        (Completion.complete withHidden [ "-" ] |> labels)
                        (isEqualTo
                            [
                                "--port"
                                "--help"
                            ])

                    assertThat (Completion.complete withHidden [ "--s" ] |> labels) (isEqualTo [])

                    assertThat
                        (Completion.complete withHidden [ "--no-t" ] |> labels)
                        (isEqualTo [])

                    assertThat (Completion.complete withHidden [ "--tok" ] |> labels) (isEqualTo [])

                    assertThat
                        (Completion.complete
                            withHidden
                            [
                                "--secret"
                                ""
                            ]
                         |> labels)
                        (isEqualTo
                            [
                                "alpha"
                                "beta"
                            ])
            )
        ]
    )
