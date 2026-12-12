module EasyBuild.Cli.Tests.Snapshots

open Scriptorium.Nib.Assertion
open Scriptorium.Nib.Snapshot
open Scriptorium.Quill

let printed (lines: string list) = String.concat "\n" lines

let snapshot (context: TestContext) (text: string) = context.snapshotWith (id, text)

let snapshotNamed (context: TestContext) (name: string) (text: string) =
    assertThat
        text
        (Snapshot.matchesWith (
            id,
            String.concat " > " (context.Path @ [ name ]),
            testFilePath = context.FilePath
        ))
