module EasyBuild.Cli.Tests.Completion

open EasyBuild.Cli
open Scriptorium.Nib.Assertion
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
                fun _ ->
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

                    assertThat rendered (isEqualTo "test\tRun the tests\nrelease\n:files")
            )

            test (
                "render adds the path prefix to the directive",
                fun _ ->
                    let rendered =
                        Completion.render
                            {
                                Candidates = []
                                Directive = CompletionDirective.Files
                                PathPrefix = "a.txt,"
                            }

                    assertThat rendered (isEqualTo ":files\ta.txt,")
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
                fun _ ->
                    for shell in Cli.shells do
                        let script = Completion.script shell "./build.sh"

                        assertThat (script.Contains "./build.sh") isTrue
                        assertThat (script.Contains "__complete") isTrue
            )

            test (
                "bash gets text that is ready to insert",
                fun _ ->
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

                    let check (line, replaced, expected) =
                        let lines = (answer line replaced).Split '\n' |> List.ofArray
                        assertThat lines.Head (isEqualTo ":nofiles")
                        assertThat (lines |> List.skip 4) (isEqualTo [ expected ])

                    [
                        "my-app --na", "--na", "--name"
                        "my-app --name tw", "tw", "two\\ words"
                        "my-app --name two\\ w", "two\\ w", "two\\ words"
                        "my-app --name \"tw", "tw", "two words"
                        "my-app --name 'two w", "two w", "two words"
                        "my-app --name=tw", "tw", "two\\ words"
                        "my-app --name=\"tw", "tw", "two words"
                        "my-app --name i", "i", "it\\'s"
                        "my-app --name \"i", "i", "it's"
                        "my-app --name 'i", "i", "it'\\''s"
                        "my-app --name \\$", "\\$", "\\$\\(touch\\ file\\)"
                        "my-app --name \"\\$", "\\$", "\\$(touch file)"
                        "my-app --name '$", "$", "$(touch file)"
                        "my-app --name a:", "", "b"
                        "my-app --name a:", "a:", "a:b"
                        "my-app --name b", "b", "back\\\\slash"
                        "my-app --name \"\" --name  \"x y\" --name tw", "tw", "two\\ words"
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
                fun _ ->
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

                    assertThat
                        (answer "my-app --files=a.txt,my\\ f" "a.txt,my\\ f")
                        (isEqualTo ":files\nmy f\n--files=a.txt,\n--files=")
            )

            test (
                "each shell gets its own format",
                fun _ ->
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

                    let check (words, expected) =
                        assertThat (Completion.answer cli words) (isEqualTo expected)

                    [
                        [
                            ":zsh"
                            "--na"
                        ],
                        ":nofiles\n--na\n\n\n---name:A name"
                        [
                            ":zsh"
                            "--name"
                            "a"
                        ],
                        ":nofiles\na\n\n\n-a\\:b"
                        [
                            ":zsh"
                            "--name"
                            "x"
                        ],
                        ":nofiles\nx\n\n\n+x\\\\="
                        [
                            ":fish"
                            "--na"
                        ],
                        ":nofiles\n--na\n\n\n--name\tA name"
                        [
                            ":fish"
                            "--name"
                            "tw"
                        ],
                        ":nofiles\ntw\n\n\ntwo words"
                        [
                            ":pwsh"
                            "new"
                            "--name"
                            "a:b"
                        ],
                        ":nofiles\n\n\n\n--name\t--name\tA name\n--help\t--help\tShow help"
                        [
                            ":pwsh"
                            "text"
                            "--na"
                        ],
                        ":nofiles\n--na\n\n\n--name\t--name\tA name"
                        [
                            ":pwsh"
                            "text"
                            "--name"
                            "tw"
                        ],
                        ":nofiles\ntw\n\n\n'two words'\ttwo words\ttwo words"
                        [
                            ":pwsh"
                            "text"
                            "--name"
                            "i"
                        ],
                        ":nofiles\ni\n\n\n'it''s'\tit's\tit's"
                        [
                            ":pwsh"
                            "list"
                            "--name"
                            "a:b,a"
                        ],
                        ":nofiles\na:b,a\n\na:b,\na:b\ta:b,a:b\ta:b,a:b"
                        [
                            ":pwsh"
                            "list"
                            "--name"
                            "a:b,t"
                        ],
                        ":nofiles\na:b,t\n\na:b,"
                    ]
                    |> List.iter check

                    for shell in Cli.shells do
                        assertThat
                            ((Completion.answer cli [ ":" + Shell.name shell ]).StartsWith ":")
                            isTrue
            )

            test (
                "a script asks for the format of its shell",
                fun _ ->
                    for shell in Cli.shells do
                        assertThat
                            ((Completion.script shell "my-app")
                                .Contains("__complete :" + Shell.name shell))
                            isTrue
            )

            test (
                "Shell.all and Cli.shells list every supported shell with its CLI name",
                fun _ ->
                    assertThat Cli.shells (isEqualTo Shell.all)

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
