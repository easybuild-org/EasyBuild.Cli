---
title: Completion
---

Every CLI can complete its commands, options and values in bash, zsh, fish and PowerShell.

Press **Run**, add a space after `deploy` and press <kbd>Tab</kbd>:

```fsharp live collapse={31-31}
open EasyBuild.Cli

type Environment =
    | Staging
    | Production

let deploy =
    args {
        let! environment =
            Argument.create
                "<ENVIRONMENT>"
                (Value.choice
                    [
                        "staging", Staging
                        "production", Production
                    ])
            |> Argument.required

        and! region =
            CliOption.create
                "--region"
                (Value.string |> Value.withCompletion (fun _ -> [ "eu-west"; "eu-north"; "us-east" ]))

        and! files = CliOption.create "--files" (Value.list ',' Value.file)

        return environment, region, files
    }

Cli.create "my-app"
|> Cli.withCommands [ Command.create "deploy" deploy ]
|> Terminal.show [ "deploy" ]
```

You can also press <kbd>Tab</kbd> after:

- `deploy staging --region` and a space
- `deploy staging --files` and a space
- `deploy staging --`

## Installing

The `completion` command prints a script, which the user saves where their shell loads it. Your program
has to be in the `PATH`, under the name you gave to `Cli.create`:

| Shell | Command |
| --- | --- |
| bash | `my-app completion bash > ~/.local/share/bash-completion/completions/my-app` |
| zsh | `mkdir -p ~/.zfunc && my-app completion zsh > ~/.zfunc/_my-app` |
| fish | `my-app completion fish > ~/.config/fish/completions/my-app.fish` |
| PowerShell | `my-app completion pwsh > (Join-Path (Split-Path $PROFILE) my-app.ps1)` |

To load the script in the current shell only:

| Shell | Command |
| --- | --- |
| bash | `eval "$(my-app completion bash)"` |
| zsh | `source <(my-app completion zsh)` |
| fish | `my-app completion fish \| source` |
| PowerShell | `my-app completion pwsh \| Out-String \| Invoke-Expression` |

When the standard output is a terminal, `completion` prints both commands to the standard error after
the script.

bash needs the [bash-completion](https://github.com/scop/bash-completion) package.

zsh needs these lines in `~/.zshrc`. If it already calls `compinit`, add only the first one, above that
call:

```sh
fpath+=~/.zfunc
autoload -Uz compinit && compinit
```

PowerShell needs this line in `$PROFILE`:

```text
. (Join-Path (Split-Path $PROFILE) my-app.ps1)
```

### Under another name

Use `--as` if the program isn't called by its own name:

::::tabs shell
:::tab bash
```bash frame=terminal
mkdir -p ~/.local/share/bash-completion
./build.sh completion bash --as ./build.sh > ~/.local/share/bash-completion/build.sh.bash
# Add once to ~/.bash_completion:
source ~/.local/share/bash-completion/build.sh.bash
```
:::
:::tab zsh
```bash frame=terminal
mkdir -p ~/.zfunc && ./build.sh completion zsh --as ./build.sh > ~/.zfunc/_build.sh
```
:::
:::tab fish
```bash frame=terminal
./build.sh completion fish --as ./build.sh > ~/.config/fish/conf.d/build.sh.fish
```
:::
:::tab PowerShell
```text frame=terminal
.\build.bat completion pwsh --as .\build.bat > (Join-Path (Split-Path $PROFILE) build.bat.ps1)
# Add once to $PROFILE:
. (Join-Path (Split-Path $PROFILE) build.bat.ps1)
```
:::
::::

A relative path like `./build.sh` is a different file in each directory. <kbd>Tab</kbd> only runs the file
if it contains this comment:

::::tabs script
:::tab build.sh
```sh
#!/bin/sh
# easybuild-cli: completion
```
:::
:::tab build.bat
```text
@echo off
rem easybuild-cli: completion
```
:::
::::

Add it to each file to complete. The user only needs to install the completion once.

If the file runs other commands before your program, their output must not mix with the suggestions. Send
it to the standard error with `>&2`, like `dotnet tool restore >&2`.

For a local .NET tool, add a function to the shell, then install the completion under its name:

::::tabs shell
:::tab bash
```bash frame=terminal
echo 'fable() { dotnet fable "$@"; }' >> ~/.bashrc
dotnet fable completion bash --as fable > ~/.local/share/bash-completion/completions/fable
```
:::
:::tab zsh
```bash frame=terminal
echo 'fable() { dotnet fable "$@"; }' >> ~/.zshrc
mkdir -p ~/.zfunc && dotnet fable completion zsh --as fable > ~/.zfunc/_fable
```
:::
:::tab fish
```bash frame=terminal
echo 'function fable; dotnet fable $argv; end' >> ~/.config/fish/config.fish
dotnet fable completion fish --as fable > ~/.config/fish/completions/fable.fish
```
:::
:::tab PowerShell
```text frame=terminal
dotnet fable completion pwsh --as fable > (Join-Path (Split-Path $PROFILE) fable.ps1)
# Add once to $PROFILE:
function fable { dotnet fable @args }
. (Join-Path (Split-Path $PROFILE) fable.ps1)
```
:::
::::

## Completing values

The suggestions depend on the [value](values.md):

| Value | Suggestions |
| --- | --- |
| `Value.choice{:fsharp}` | The words of the list |
| `Value.file{:fsharp}`, `Value.directory{:fsharp}` | Files or directories |
| `Value.withCompletion{:fsharp}` | The ones your function returns |
| `Value.withCompletionCandidates{:fsharp}` | The ones your function returns, with a description next to each |

`Value.list` and `Value.keyValue` complete each of their parts.

When the function of a file or directory value returns no candidates, the shell completes paths.

A suggestion that contains a control character, like a tab, is not offered. Each control character in a
description is shown as a space.

zsh, fish and PowerShell show the descriptions. bash shows only the candidates:

```fsharp
Value.string
|> Value.withCompletionCandidates (fun _ ->
    [
        { Label = "eu-west"; Description = "Ireland" }
        { Label = "us-east"; Description = "Virginia" }
    ]
)
```

## Supporting another shell

Call the hidden `__complete` command with the words typed so far, the last one being the word to
complete:

```bash frame=terminal
my-app __complete deploy ""
```

```text
staging
production
:nofiles
```

Each line is a suggestion, with an optional description after a tab. The last line tells the shell
what to do:

| Last line | Meaning |
| --- | --- |
| `:nofiles` | Only show these suggestions |
| `:files` | Complete files |
| `:directories` | Complete directories |
| `:default` | Also do what the shell does by default |

`:files` and `:directories` may be followed by a tab and a prefix. The path to complete starts after
this prefix. For example, `my-app __complete deploy staging --files a.txt,sr` ends with
`:files<TAB>a.txt,`.

From F#, `Completion.complete` gives you the same result.
