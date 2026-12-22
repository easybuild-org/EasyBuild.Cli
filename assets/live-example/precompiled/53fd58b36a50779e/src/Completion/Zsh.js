
import { ShellDriver, ShellDriverModule_answer } from "./Shell.js";
import { isNullOrEmpty, replace, getCharAtIndex } from "fable-library-js/String.js";

function answer(complete, words) {
    return ShellDriverModule_answer(complete, words, "", (_arg, candidate) => {
        const kind = ("/=:@,".indexOf(getCharAtIndex(candidate.Label, (candidate.Label.length - 1) | 0)) >= 0) ? "+" : "-";
        const label = replace(replace(candidate.Label, "\\", "\\\\"), ":", "\\:");
        return isNullOrEmpty(candidate.Description) ? (kind + label) : (((kind + label) + ":") + candidate.Description);
    });
}

const script = "#compdef __BASENAME__\n__FUNCTION__() {\n__GUARD__    local -a lines complete partial\n    local line prefix\n    lines=(\"${(@f)$(__COMMAND__ __complete :zsh \"${(@Q)words[2,CURRENT-1]}\" \"${(Q)PREFIX}\" 2>/dev/null | command tr -d \'\\r\')}\")\n    prefix=\"${lines[3]}\"\n    for line in \"${(@)lines[5,-1]}\"; do\n        if [[ \"$line\" == +* ]]; then partial+=(\"${line#?}\"); else complete+=(\"${line#?}\"); fi\n    done\n    (( ${#complete} )) && _describe \'values\' complete\n    (( ${#partial} )) && _describe \'values\' partial -S \'\'\n    if [[ -n \"$prefix\" ]]; then compset -P \"${(b)prefix}\" || compset -P \"${(b)${(q)prefix}}\"; fi\n    case \"${lines[1]}\" in\n        :files|:default) _files ;;\n        :directories) _files -/ ;;\n    esac\n}\n# compstate exists when compinit loads this file from fpath, and not when the file is sourced.\nif (( ${+compstate} )); then\n    __FUNCTION__ \"$@\"\nelse\n    compdef __FUNCTION__ __BASENAME__\nfi\n";

export const driver = new ShellDriver(script, "    command grep -qF \'easybuild-cli: completion\' __COMMAND__ 2>/dev/null || { _files; return; }\n", answer);

