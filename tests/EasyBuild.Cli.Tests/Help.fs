module EasyBuild.Cli.Tests.Help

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
    | Publish of Target * (string * string) option

let cli =
    Cli.create "my-app"
    |> Cli.withHelp "Build and ship my application"
    |> Cli.withVersion "1.0.0"
    |> Cli.withCommands
        [
            args {
                let! project =
                    Argument.create "<PROJECT>" Value.file
                    |> Argument.withHelp "Project to build"
                    |> Argument.required

                and! configuration =
                    CliOption.create
                        "--configuration"
                        (Value.choice
                            [
                                "debug", "debug"
                                "release", "release"
                            ])
                    |> CliOption.withShort 'c'
                    |> CliOption.withHelp "Build configuration"
                    |> CliOption.withEnvironmentVariable "CONFIGURATION"
                    |> CliOption.defaultTo "debug"

                return project, configuration
            }
            |> Command.create "build"
            |> Command.withHelp
                "Build the project\n\nCompiles the project and its references. The output goes to bin/<CONFIGURATION>."
            |> Command.withExample "my-app build src/App.fsproj -c release"
            |> Command.map Build

            Command.group
                "test"
                [
                    Flag.create "--watch"
                    |> Flag.withShort 'w'
                    |> Flag.withHelp "Re-run on change"
                    |> Flag.bool
                    |> Command.create "javascript"
                    |> Command.withAlias "js"
                    |> Command.withHelp "Run the JavaScript tests"

                    Flag.create "--watch"
                    |> Flag.bool
                    |> Command.create "jest"
                    |> Command.withHelp "Run the Jest tests"
                    |> Command.deprecated "Use 'test javascript' instead"
                ]
            |> Command.withHelp "Run the tests"
            |> Command.map Test

            args {
                let! target =
                    Args.oneOf
                        [
                            CliOption.create "--runtime" Value.string
                            |> CliOption.withHelp "Target runtime"
                            |> CliOption.required
                            |> Args.map Runtime

                            Flag.create "--portable"
                            |> Flag.withHelp "Framework-dependent build"
                            |> Flag.bool
                            |> Args.map (fun _ -> Portable)
                        ]

                and! signing =
                    Args.optional (
                        args {
                            let! key =
                                CliOption.create "--key" Value.file
                                |> CliOption.withHelp "Signing key"
                                |> CliOption.required

                            and! password =
                                CliOption.create "--password" Value.string
                                |> CliOption.withHelp "Key password"
                                |> CliOption.required

                            return key, password
                        }
                    )

                return target, signing
            }
            |> Command.create "publish"
            |> Command.withHelp "Publish the application"
            |> Command.map Publish
        ]
    |> Cli.withGlobals (
        Flag.create "--verbose"
        |> Flag.withShort 'v'
        |> Flag.withHelp "More output"
        |> Flag.count
    )

let render path =
    Help.page cli HelpDetail.Long path |> Help.render

let renderShort path =
    Help.page cli HelpDetail.Short path |> Help.render

let networkCli =
    Cli.create "server"
    |> Cli.withArgs (
        args {
            let! port =
                CliOption.create "--port" Value.int
                |> CliOption.withHelp "Port to listen on"
                |> CliOption.defaultTo 8080

            and! host =
                CliOption.create "--host" Value.string
                |> CliOption.withHelp "Host to bind"
                |> CliOption.defaultTo "localhost"
                |> Args.withHeading "Network"

            and! log = Flag.create "--log" |> Flag.withHelp "Write a log" |> Flag.bool
            return port, host, log
        }
    )

let tests =
    testList (
        "Help",
        [
            test ("long help of the root", fun context -> snapshot context (render []))

            test ("short help of the root", fun context -> snapshot context (renderShort []))

            test ("long help of a group", fun context -> snapshot context (render [ "test" ]))

            test ("long help of a command", fun context -> snapshot context (render [ "build" ]))

            test (
                "short help of a command keeps the first paragraph and drops defaults and examples",
                fun context -> snapshot context (renderShort [ "build" ])
            )

            test (
                "exclusive and all-or-none groups get their own section",
                fun context -> snapshot context (render [ "publish" ])
            )

            test (
                "a deprecated command says so",
                fun context ->
                    snapshot
                        context
                        (render
                            [
                                "test"
                                "jest"
                            ])
            )

            test (
                "the built-in completion command shows how to install the script",
                fun context -> snapshot context (render [ "completion" ])
            )

            test (
                "the install commands of a CLI named by a path use the file name",
                fun context ->
                    Cli.create "./build.sh"
                    |> Cli.withArgs (Args.succeed ())
                    |> fun cli -> Help.page cli HelpDetail.Long [ "completion" ] |> Help.render
                    |> snapshot context
            )

            test (
                "help leaves out an empty default",
                fun context ->
                    let text =
                        Cli.create "upload"
                        |> Cli.withArgs (
                            args {
                                let! files =
                                    CliOption.create "--files" (Value.list ',' Value.file)
                                    |> CliOption.defaultTo []

                                and! name =
                                    CliOption.create "--name" Value.string |> CliOption.defaultTo ""

                                return files, name
                            }
                        )
                        |> fun cli -> Help.page cli HelpDetail.Long [] |> Help.render

                    assertThat (text.Contains "[default") isFalse
                    snapshot context text
            )

            test (
                "an option group with a heading gets its own section",
                fun context ->
                    snapshot context (Help.page networkCli HelpDetail.Long [] |> Help.render)
            )

            test (
                "help wraps descriptions under their column at the given width",
                fun context ->
                    snapshot
                        context
                        (Help.page cli HelpDetail.Long [ "build" ]
                         |> Help.renderWith TextStyle.plain (Some 60))
            )

            test (
                "help puts descriptions under their label when the column is too narrow",
                fun context ->
                    snapshot
                        context
                        (Help.page cli HelpDetail.Long [ "build" ]
                         |> Help.renderWith TextStyle.plain (Some 32))
            )

            test (
                "wrap breaks at spaces, keeps explicit lines and leaves long words whole",
                fun _ ->
                    assertThat
                        (Help.wrap 10 "one two three four")
                        (isEqualTo
                            [
                                "one two"
                                "three four"
                            ])

                    assertThat
                        (Help.wrap 10 "first\n\nsecond")
                        (isEqualTo
                            [
                                "first"
                                ""
                                "second"
                            ])

                    assertThat
                        (Help.wrap 4 "abcdefgh ij")
                        (isEqualTo
                            [
                                "abcdefgh"
                                "ij"
                            ])
            )

            test (
                "a nested command shows its full path in the usage",
                fun _ ->
                    assertThat
                        (Help.page
                            cli
                            HelpDetail.Long
                            [
                                "test"
                                "javascript"
                            ])
                            .Usage
                        (isEqualTo "my-app test javascript [OPTIONS]")
            )

            test (
                "help shows that an option with an implicit value can be written without it",
                fun context ->
                    let text =
                        Cli.create "release"
                        |> Cli.withArgs (
                            CliOption.create
                                "--pre-release"
                                (Value.string |> Value.withPlaceholder "<PREFIX>")
                            |> CliOption.withImplicitValue "beta"
                            |> CliOption.required
                        )
                        |> fun cli -> Help.page cli HelpDetail.Long [] |> Help.render

                    snapshot context text
            )

            test (
                "Options renders before custom heading sections, and Global options before global heading sections",
                fun _ ->
                    let compileArgs =
                        args {
                            let! language =
                                CliOption.create "--lang" Value.string
                                |> CliOption.withHelp "Target language"
                                |> CliOption.defaultTo "js"

                            and! outputDirectory =
                                CliOption.create "--outDir" Value.directory
                                |> CliOption.withHelp "Output directory"
                                |> CliOption.optional

                            and! sourceMaps =
                                Flag.create "--sourceMaps"
                                |> Flag.withHelp "Emit source maps"
                                |> Flag.bool
                                |> Args.withHeading "Output"

                            and! dumpSyntaxTree =
                                Flag.create "--debugAst"
                                |> Flag.withHelp "Dump the AST"
                                |> Flag.bool
                                |> Args.withHeading "Internal"

                            return language, outputDirectory, sourceMaps, dumpSyntaxTree
                        }

                    let globals =
                        args {
                            let! verbose =
                                Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.bool

                            and! trace =
                                Flag.create "--trace" |> Flag.bool |> Args.withHeading "Diagnostics"

                            return verbose, trace
                        }

                    let leafCli =
                        Cli.create "fable" |> Cli.withGlobals globals |> Cli.withArgs compileArgs

                    let leafPage = Help.page leafCli HelpDetail.Long []

                    assertThat
                        (leafPage.Sections |> List.map _.Heading)
                        (isEqualTo
                            [
                                "Options"
                                "Output"
                                "Internal"
                                "Global options"
                                "Diagnostics"
                            ])

                    let groupCli =
                        Cli.create "fable"
                        |> Cli.withGlobals globals
                        |> Cli.withCommands
                            [
                                Command.create "compile" compileArgs
                                |> Command.asDefault
                                |> Command.map ignore
                                Command.create "clean" (Args.succeed ())
                            ]

                    let groupPage = Help.page groupCli HelpDetail.Long []

                    assertThat
                        (groupPage.Sections |> List.map _.Heading)
                        (isEqualTo
                            [
                                "Commands"
                                "Options"
                                "Output"
                                "Internal"
                                "Global options"
                                "Diagnostics"
                            ])
            )

            test (
                "help shows flag defaults as on or off",
                fun context ->
                    let flagCli =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            args {
                                let! color =
                                    Flag.create "--color"
                                    |> Flag.withHelp "Use color"
                                    |> Flag.withNegation
                                    |> Flag.defaultTo true

                                and! cache =
                                    Flag.create "--cache"
                                    |> Flag.withHelp "Use cache"
                                    |> Flag.defaultTo false

                                return color, cache
                            }
                        )

                    snapshotNamed
                        context
                        "long"
                        (Help.page flagCli HelpDetail.Long [] |> Help.render)

                    let shortHelp = Help.page flagCli HelpDetail.Short [] |> Help.render
                    assertThat (shortHelp.Contains "[default:") isFalse
                    snapshotNamed context "short" shortHelp
            )

            test (
                "help shows possible values for an option with more than four choices",
                fun context ->
                    let levels =
                        Value.choice
                            [
                                "trace", "trace"
                                "debug", "debug"
                                "info", "info"
                                "warn", "warn"
                                "error", "error"
                            ]

                    let logCli =
                        Cli.create "log"
                        |> Cli.withArgs (
                            CliOption.create "--level" levels
                            |> CliOption.withShort 'l'
                            |> CliOption.withHelp "Log level"
                            |> CliOption.defaultTo "info"
                        )

                    snapshotNamed
                        context
                        "long"
                        (Help.page logCli HelpDetail.Long [] |> Help.render)

                    let shortText = Help.page logCli HelpDetail.Short [] |> Help.render
                    assertThat (shortText.Contains "[default:") isFalse
                    snapshotNamed context "short" shortText
            )

            test (
                "help shows possible values when a choice option overrides its placeholder and avoids duplicating inline choices",
                fun context ->
                    let customCli =
                        Cli.create "build"
                        |> Cli.withArgs (
                            args {
                                let! config =
                                    CliOption.create
                                        "--config"
                                        (Value.choice
                                            [
                                                "debug", "debug"
                                                "release", "release"
                                            ]
                                         |> Value.withPlaceholder "<CONFIG>")
                                    |> CliOption.withHelp "Build configuration"
                                    |> CliOption.optional

                                and! mode =
                                    CliOption.create
                                        "--mode"
                                        (Value.choice
                                            [
                                                "fast", "fast"
                                                "safe", "safe"
                                            ])
                                    |> CliOption.withHelp "Run mode"
                                    |> CliOption.optional

                                return config, mode
                            }
                        )

                    let text = Help.page customCli HelpDetail.Long [] |> Help.render
                    assertThat (text.Contains "[possible values: fast, safe]") isFalse
                    snapshot context text
            )

            test (
                "Argument.defaultTo shows its default in long help only and skips empty defaults",
                fun _ ->
                    let app =
                        Cli.create "build"
                        |> Cli.withArgs (
                            args {
                                let! configuration =
                                    Argument.create
                                        "<CONFIG>"
                                        (Value.choice
                                            [
                                                "debug", "debug"
                                                "release", "release"
                                            ])
                                    |> Argument.withHelp "Build configuration"
                                    |> Argument.defaultTo "debug"

                                and! tag =
                                    Argument.create "<TAG>" Value.string
                                    |> Argument.withHelp "Optional tag"
                                    |> Argument.defaultTo ""

                                return configuration, tag
                            }
                        )

                    let longHelp = Help.page app HelpDetail.Long [] |> Help.render
                    let shortHelp = Help.page app HelpDetail.Short [] |> Help.render

                    assertThat
                        (longHelp.Contains "Usage: build [OPTIONS] [<CONFIG>] [<TAG>]")
                        isTrue

                    assertThat
                        (longHelp.Contains
                            "Build configuration [possible values: debug, release] [default: debug]")
                        isTrue

                    assertThat (longHelp.Contains "Optional tag [default") isFalse
                    assertThat (shortHelp.Contains "[default: debug]") isFalse
            )

            test (
                "Argument.atLeastOne shows as required repeatable in usage",
                fun _ ->
                    let app =
                        Cli.create "copy"
                        |> Cli.withArgs (
                            args {
                                let! target =
                                    Argument.create "<TARGET>" Value.directory |> Argument.required

                                and! files =
                                    Argument.create "<FILES>" Value.file
                                    |> Argument.withHelp "Files to copy"
                                    |> Argument.atLeastOne

                                return target, files
                            }
                        )

                    let text = Help.page app HelpDetail.Long [] |> Help.render

                    assertThat (text.Contains "Usage: copy [OPTIONS] <TARGET> <FILES>...") isTrue
                    assertThat (text.Contains "  <FILES>   Files to copy") isTrue
            )

            test (
                "CliOption.atLeastOne shows as required in help and usage",
                fun _ ->
                    let app =
                        Cli.create "compile"
                        |> Cli.withArgs (
                            args {
                                let! defines =
                                    CliOption.create
                                        "--define"
                                        (Value.string |> Value.withPlaceholder "<SYMBOL>")
                                    |> CliOption.withShort 'D'
                                    |> CliOption.withHelp "Preprocessor symbol"
                                    |> CliOption.atLeastOne

                                and! tags =
                                    CliOption.create
                                        "--tag"
                                        (Value.string |> Value.withPlaceholder "<TAG>")
                                    |> CliOption.withImplicitValue "latest"
                                    |> CliOption.atLeastOne

                                return defines, tags
                            }
                        )

                    let text = Help.page app HelpDetail.Long [] |> Help.render

                    assertThat
                        (text.Contains "Usage: compile [OPTIONS] --define <SYMBOL> --tag[=<TAG>]")
                        isTrue

                    assertThat
                        (text.Contains "-D, --define <SYMBOL>  Preprocessor symbol [required]")
                        isTrue

                    assertThat (text.Contains "    --tag[=<TAG>]      [required]") isTrue
            )

            test (
                "CliOption.withPlaceholder updates help, usage, rest and keeps defaultTo",
                fun _ ->
                    let text =
                        Cli.create "server"
                        |> Cli.withArgs (
                            args {
                                let! port =
                                    CliOption.create "--port" Value.int
                                    |> CliOption.withPlaceholder "<PORT>"
                                    |> CliOption.required

                                and! host =
                                    CliOption.create "--host" Value.string
                                    |> CliOption.withPlaceholder "<HOST>"
                                    |> CliOption.defaultTo "localhost"

                                and! exec =
                                    CliOption.create "--exec" Value.string
                                    |> CliOption.withPlaceholder "<CMD>"
                                    |> CliOption.rest

                                return port, host, exec
                            }
                        )
                        |> fun cli -> Help.page cli HelpDetail.Long [] |> Help.render

                    assertThat (text.Contains "Usage: server [OPTIONS] --port <PORT>") isTrue
                    assertThat (text.Contains "--port <PORT>") isTrue
                    assertThat (text.Contains "--host <HOST>") isTrue
                    assertThat (text.Contains "[default: localhost]") isTrue
                    assertThat (text.Contains "--exec <CMD>...") isTrue
            )

            test (
                "hidden options and flags are omitted from help and usage, and empty sections disappear",
                fun _ ->
                    let hiddenCli =
                        Cli.create "tool"
                        |> Cli.withGlobals (
                            Flag.create "--secret-global"
                            |> Flag.withShort 's'
                            |> Flag.hidden
                            |> Flag.bool
                        )
                        |> Cli.withArgs (
                            args {
                                let! visible =
                                    CliOption.create "--port" Value.int
                                    |> CliOption.withHelp "Port"
                                    |> CliOption.optional

                                and! hiddenRequired =
                                    CliOption.create "--token" Value.string
                                    |> CliOption.withPlaceholder "<TOKEN>"
                                    |> CliOption.hidden
                                    |> CliOption.required

                                and! hiddenFlag = Flag.create "--debug" |> Flag.hidden |> Flag.bool

                                and! hiddenSection =
                                    CliOption.create "--internal" Value.string
                                    |> CliOption.hidden
                                    |> CliOption.optional
                                    |> Args.withHeading "Internal"

                                and! hiddenGroup =
                                    Args.optional (
                                        Flag.create "--legacy" |> Flag.hidden |> Flag.bool
                                    )

                                and! speed =
                                    Args.oneOf
                                        [
                                            Flag.create "--fast"
                                            |> Flag.bool
                                            |> Args.map (fun _ -> "fast")

                                            Flag.create "--slow"
                                            |> Flag.hidden
                                            |> Flag.bool
                                            |> Args.map (fun _ -> "slow")
                                        ]

                                return
                                    visible,
                                    hiddenRequired,
                                    hiddenFlag,
                                    hiddenSection,
                                    hiddenGroup,
                                    speed
                            }
                        )

                    let page = Help.page hiddenCli HelpDetail.Long []
                    let text = Help.render page

                    assertThat page.Usage (isEqualTo "tool [OPTIONS]")
                    assertThat (text.Contains "--port") isTrue
                    assertThat (text.Contains "--token") isFalse
                    assertThat (text.Contains "--debug") isFalse
                    assertThat (text.Contains "--secret-global") isFalse
                    assertThat (text.Contains "Global options:") isFalse
                    assertThat (text.Contains "--internal") isFalse
                    assertThat (text.Contains "Internal:") isFalse
                    assertThat (text.Contains "--legacy") isFalse
                    assertThat (text.Contains "all or none") isFalse
                    assertThat (text.Contains "Options (one of):") isTrue
                    assertThat (text.Contains "--fast") isTrue
                    assertThat (text.Contains "--slow") isFalse
            )

            test (
                "a oneOf alternative with several options is a group of its own in help",
                fun _ ->
                    let login (passwordHidden: bool) =
                        Cli.create "tool"
                        |> Cli.withArgs (
                            Args.oneOf
                                [
                                    CliOption.create "--token" Value.string
                                    |> CliOption.withHelp "API token"
                                    |> CliOption.required
                                    |> Args.map ignore

                                    args {
                                        let! _ =
                                            CliOption.create "--user" Value.string
                                            |> CliOption.withHelp "User name"
                                            |> CliOption.required

                                        and! _ =
                                            CliOption.create "--password" Value.string
                                            |> CliOption.withHelp "Password"
                                            |> (if passwordHidden then
                                                    CliOption.hidden
                                                else
                                                    id)
                                            |> CliOption.required

                                        return ()
                                    }
                                ]
                        )

                    let text cli =
                        Help.page cli HelpDetail.Short [] |> Help.render

                    assertThat
                        ((text (login false)).Contains
                            "Options (one of):\n  --token <VALUE>     API token\n\n  --user <VALUE>      User name\n  --password <VALUE>  Password")
                        isTrue

                    assertThat
                        ((text (login true)).Contains
                            "Options (one of):\n  --token <VALUE>  API token\n  --user <VALUE>   User name")
                        isTrue
            )

            test (
                "the alternatives of a nested oneOf are groups of their own in help",
                fun _ ->
                    let option name =
                        CliOption.create name Value.string |> CliOption.required |> Args.map ignore

                    let cli =
                        Cli.create "tool"
                        |> Cli.withArgs (
                            Args.oneOf
                                [
                                    Args.map2
                                        (fun _ _ -> ())
                                        (option "--user")
                                        (option "--password")
                                    Args.oneOf
                                        [
                                            option "--token"
                                            option "--sso"
                                        ]
                                    |> Args.withHeading "Single sign-on"
                                ]
                        )

                    assertThat
                        ((Help.page cli HelpDetail.Short [] |> Help.render).Contains
                            "Options (one of):\n  --user <VALUE>\n  --password <VALUE>\n\n  --token <VALUE>\n\n  --sso <VALUE>")
                        isTrue
            )

            test (
                "deprecated options and flags are marked [deprecated] in short and long help",
                fun _ ->
                    let deprecatedCli =
                        Cli.create "tool"
                        |> Cli.withArgs (
                            args {
                                let! oldPort =
                                    CliOption.create "--old-port" Value.int
                                    |> CliOption.withHelp "Legacy port"
                                    |> CliOption.deprecated "Use '--port' instead"
                                    |> CliOption.defaultTo 8080

                                and! oldFlag =
                                    Flag.create "--quiet-old"
                                    |> Flag.deprecated "Use '--quiet' instead"
                                    |> Flag.bool

                                return oldPort, oldFlag
                            }
                        )

                    let longText = Help.page deprecatedCli HelpDetail.Long [] |> Help.render
                    let shortText = Help.page deprecatedCli HelpDetail.Short [] |> Help.render

                    assertThat (longText.Contains "[deprecated] Legacy port [default: 8080]") isTrue

                    assertThat (shortText.Contains "[deprecated] Legacy port") isTrue
                    assertThat (shortText.Contains "[default: 8080]") isFalse
                    assertThat (longText.Contains "--quiet-old") isTrue
                    assertThat (longText.Contains "  [deprecated]") isTrue
                    assertThat (shortText.Contains "  [deprecated]") isTrue
            )
        ]
    )
