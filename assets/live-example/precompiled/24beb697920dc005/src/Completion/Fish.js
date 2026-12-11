
import { ShellDriver, ShellDriverModule_answer } from "./Shell.js";
import { isNullOrEmpty } from "fable-library-js/String.js";

function answer(complete, words) {
    return ShellDriverModule_answer(complete, words, "", (_arg, candidate) => (isNullOrEmpty(candidate.Description) ? candidate.Label : ((candidate.Label + "\t") + candidate.Description)));
}

const script = "function __FUNCTION__\n    set -l tokens (commandline -opc)\n    set -l current (commandline -oct)\n__GUARD__    type -q __COMMAND__; or return\n    set -l lines (__COMMAND__ __complete :fish $tokens[2..-1] \"$current\" 2>/dev/null)\n    set -l paths\n    switch \"$lines[1]\"\n        case :files :default\n            set paths (__fish_complete_path \"$lines[2]\")\n        case :directories\n            set paths (__fish_complete_directories \"$lines[2]\")\n    end\n    if set -q lines[5]\n        printf \'%s\\n\' $lines[5..-1]\n    end\n    if set -q paths[1]\n        printf \'%s\\n\' \"$lines[3]\"$paths\n    end\nend\ncomplete -c __BASENAME__ -k -f -a \'(__FUNCTION__)\'\n";

export const driver = new ShellDriver(script, "    command grep -qF \'easybuild-cli: completion\' __COMMAND__ 2>/dev/null; or begin; __fish_complete_path \"$current\"; return; end\n", answer);

