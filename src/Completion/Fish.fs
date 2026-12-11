module internal EasyBuild.Cli.Shells.Fish

open System
open EasyBuild.Cli

let private answer (complete: string list -> CompletionResult) (words: string list) : string =
    ShellDriver.answer
        complete
        words
        ""
        (fun _ candidate ->
            if String.IsNullOrEmpty candidate.Description then
                Some candidate.Label
            else
                Some(candidate.Label + "\t" + candidate.Description)
        )

let private script =
    """function __FUNCTION__
    set -l tokens (commandline -opc)
    set -l current (commandline -oct)
__GUARD__    type -q __COMMAND__; or return
    set -l lines (__COMMAND__ __complete :fish $tokens[2..-1] "$current" 2>/dev/null)
    set -l paths
    switch "$lines[1]"
        case :files :default
            set paths (__fish_complete_path "$lines[2]")
        case :directories
            set paths (__fish_complete_directories "$lines[2]")
    end
    if set -q lines[5]
        printf '%s\n' $lines[5..-1]
    end
    if set -q paths[1]
        printf '%s\n' "$lines[3]"$paths
    end
end
complete -c __BASENAME__ -k -f -a '(__FUNCTION__)'
"""

let driver: ShellDriver =
    {
        Script = script
        Guard =
            "    command grep -qF '"
            + ShellDriver.marker
            + "' __COMMAND__ 2>/dev/null; or begin; __fish_complete_path \"$current\"; return; end\n"
        Answer = answer
    }
