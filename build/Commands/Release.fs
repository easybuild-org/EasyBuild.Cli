module EasyBuild.Commands.Release

open System.IO
open EasyBuild.Tools.DotNet
open EasyBuild.Workspace

let run () =
    Test.run false

    let project = FileInfo Workspace.src.``EasyBuild.Cli.fsproj``
    let nupkgPath = DotNet.pack (projectFile = project)
    DotNet.nugetPush (nupkgPath, skipDuplicate = true)
