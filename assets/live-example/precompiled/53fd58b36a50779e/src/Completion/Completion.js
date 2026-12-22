
import { replace, format, getCharAtIndex, startsWith, join, isNullOrEmpty, split, indexOfAny } from "fable-library-js/String.js";
import { last } from "fable-library-js/Array.js";
import { ShellModule_all, ShellModule_name } from "../Definition.js";
import { tail, tryHead, tryFind, append, map, ofSeq, singleton, ofArray } from "fable-library-js/List.js";
import { complete } from "./Candidates.js";
import { CompletionDirectiveModule_name } from "./Types.js";
import { driver as driver_1 } from "./Zsh.js";
import { driver as driver_2 } from "./Fish.js";
import { driver as driver_3 } from "./PowerShell.js";
import { driver as driver_4 } from "./Bash.js";
import { equals } from "fable-library-js/Util.js";
import { collect } from "fable-library-js/Seq.js";
import { isLetter, isDigit } from "fable-library-js/Char.js";

function CompletionInstall_isPath(name) {
    return indexOfAny(name, ["/", "\\"]) >= 0;
}

function CompletionInstall_baseName(name) {
    return last(split(name, ["/", "\\"]));
}

/**
 * The command that prints the script of <c>shell</c> for <c>commandName</c>.
 */
export function CompletionInstall_invocation(cliName, shell, commandName) {
    if (commandName === cliName) {
        return `${cliName || ""} completion ${ShellModule_name(shell) || ""}`;
    }
    else {
        return `${cliName || ""} completion ${ShellModule_name(shell) || ""} --as ${commandName || ""}`;
    }
}

/**
 * The command that loads the script that <c>invocation</c> prints in the current shell.
 */
export function CompletionInstall_tryIt(shell, invocation) {
    switch (shell.tag) {
        case 1:
            return `source <(${invocation || ""})`;
        case 2:
            return `${invocation || ""} | source`;
        case 3:
            return `${invocation || ""} | Out-String | Invoke-Expression`;
        default:
            return `eval "$(${invocation || ""})"`;
    }
}

/**
 * The steps that save the script that <c>invocation</c> prints where the shell loads it for <c>commandName</c>.
 */
export function CompletionInstall_steps(shell, invocation, commandName) {
    const name = CompletionInstall_baseName(commandName);
    const matchValue = CompletionInstall_isPath(commandName);
    switch (shell.tag) {
        case 1:
            return ofArray([`mkdir -p ~/.zfunc && ${invocation || ""} > ~/.zfunc/_${name || ""}`, "In ~/.zshrc, add \'fpath+=~/.zfunc\' before \'compinit\'"]);
        case 2:
            if (matchValue) {
                return singleton(`${invocation || ""} > ~/.config/fish/conf.d/${name || ""}.fish`);
            }
            else {
                return singleton(`${invocation || ""} > ~/.config/fish/completions/${name || ""}.fish`);
            }
        case 3:
            return ofArray([`${invocation || ""} > (Join-Path (Split-Path $PROFILE) ${name || ""}.ps1)`, `In $PROFILE, add '. (Join-Path (Split-Path $PROFILE) ${name || ""}.ps1)'`]);
        default:
            if (matchValue) {
                return ofArray([`mkdir -p ~/.local/share/bash-completion && ${invocation || ""} > ~/.local/share/bash-completion/${name || ""}.bash`, `In ~/.bash_completion, add 'source ~/.local/share/bash-completion/${name || ""}.bash'`]);
            }
            else {
                return singleton(`${invocation || ""} > ~/.local/share/bash-completion/completions/${name || ""}`);
            }
    }
}

/**
 * Gives the completion candidates for the words after the program name.
 * 
 * The last word is the word that the user completes. It can be empty.
 */
export function Completion_complete(cli, words) {
    return complete(cli, ofSeq(words));
}

/**
 * Writes a completion result for the script of a shell that the library does not support.
 */
export function Completion_render(result) {
    const lines = map((candidate) => {
        if (isNullOrEmpty(candidate.Description)) {
            return candidate.Label;
        }
        else {
            return (candidate.Label + "\t") + candidate.Description;
        }
    }, result.Candidates);
    const directive = CompletionDirectiveModule_name(result.Directive);
    return join("\n", append(lines, singleton((result.PathPrefix === "") ? directive : ((directive + "\t") + result.PathPrefix))));
}

function Completion_driver(shell) {
    switch (shell.tag) {
        case 1:
            return driver_1;
        case 2:
            return driver_2;
        case 3:
            return driver_3;
        default:
            return driver_4;
    }
}

/**
 * Gives the text to print for a completion request.
 */
export function Completion_answer(cli, words) {
    const words_1 = ofSeq(words);
    const shell_1 = tryFind((shell) => equals(tryHead(words_1), ":" + ShellModule_name(shell)), ShellModule_all);
    if (shell_1 == null) {
        return Completion_render(complete(cli, words_1));
    }
    else {
        return Completion_driver(shell_1).Answer((words_2) => complete(cli, words_2), tail(words_1));
    }
}

function Completion_isRelativePath(commandName) {
    if ((indexOfAny(commandName, ["/", "\\"]) > 0) && !startsWith(commandName, "~", 4)) {
        return (commandName[1] ?? getCharAtIndex(commandName, 1)) !== ":";
    }
    else {
        return false;
    }
}

/**
 * Gives the completion script for <c>shell</c>.
 * 
 * The script calls <c>commandName</c> to get the candidates.
 * When it is a relative path, the script calls it only if the file contains <c>easybuild-cli: completion</c>.
 */
export function Completion_script(shell, commandName) {
    const driver = Completion_driver(shell);
    const functionName = ("_" + (Array.from(collect((character) => {
        let copyOfStruct;
        if ((isDigit(character) ? true : isLetter(character)) ? true : (character === "_")) {
            return character;
        }
        else {
            return ("_" + ((copyOfStruct = ~~character.charCodeAt(0), format('{0:' + "x" + '}', copyOfStruct)))) + "_";
        }
    }, commandName.split(""))).join(''))) + "_completion";
    const baseName = last(split(commandName, ["/", "\\"]));
    return replace(replace(replace(replace(driver.Script, "__GUARD__", Completion_isRelativePath(commandName) ? driver.Guard : ""), "__FUNCTION__", functionName), "__BASENAME__", baseName), "__COMMAND__", commandName);
}

