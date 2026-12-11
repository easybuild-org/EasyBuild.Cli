module internal EasyBuild.Cli.Shells.Zsh

open System
open EasyBuild.Cli

let private answer (complete: string list -> CompletionResult) (words: string list) : string =
    ShellDriver.answer
        complete
        words
        ""
        (fun _ candidate ->
            // zsh adds no space after a candidate that the user continues.
            let kind =
                if "/=:@,".Contains(string candidate.Label.[candidate.Label.Length - 1]) then
                    "+"
                else
                    "-"

            // _describe reads a backslash and a colon as its own syntax.
            let label = candidate.Label.Replace("\\", "\\\\").Replace(":", "\\:")

            if String.IsNullOrEmpty candidate.Description then
                Some(kind + label)
            else
                Some(kind + label + ":" + candidate.Description)
        )

let private script =
    """#compdef __BASENAME__
__FUNCTION__() {
__GUARD__    local -a lines complete partial
    local line prefix
    lines=("${(@f)$(__COMMAND__ __complete :zsh "${(@Q)words[2,CURRENT-1]}" "${(Q)PREFIX}" 2>/dev/null | command tr -d '\r')}")
    prefix="${lines[3]}"
    for line in "${(@)lines[5,-1]}"; do
        if [[ "$line" == +* ]]; then partial+=("${line#?}"); else complete+=("${line#?}"); fi
    done
    (( ${#complete} )) && _describe 'values' complete
    (( ${#partial} )) && _describe 'values' partial -S ''
    if [[ -n "$prefix" ]]; then compset -P "${(b)prefix}" || compset -P "${(b)${(q)prefix}}"; fi
    case "${lines[1]}" in
        :files|:default) _files ;;
        :directories) _files -/ ;;
    esac
}
# compstate exists when compinit loads this file from fpath, and not when the file is sourced.
if (( ${+compstate} )); then
    __FUNCTION__ "$@"
else
    compdef __FUNCTION__ __BASENAME__
fi
"""

let driver: ShellDriver =
    {
        Script = script
        Guard =
            "    command grep -qF '"
            + ShellDriver.marker
            + "' __COMMAND__ 2>/dev/null || { _files; return; }\n"
        Answer = answer
    }
