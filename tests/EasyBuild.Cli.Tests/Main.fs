module EasyBuild.Cli.Tests.Main

open type Scriptorium.Quill.Runner

[<EntryPoint>]
let main _ =
    runTests
        [
            Value.tests
            Args.tests
            Tokenizer.tests
            Cli.tests
            Sources.tests
            Completion.tests
            Help.tests
            Verify.tests
            Report.tests
            Run.tests
            Regressions.tests
        ]
