@echo off
rem easybuild-cli: completion

dotnet tool restore >&2
dotnet run --project build/EasyBuild.fsproj -- %*
