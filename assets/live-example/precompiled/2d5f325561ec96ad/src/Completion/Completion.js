
import { complete as complete_1 } from "./Candidates.js";
import { tail, tryHead, tryFind, singleton, append, map, ofSeq } from "fable-library-js/List.js";
import { replace, split, format, startsWith, indexOfAny, join, isNullOrEmpty } from "fable-library-js/String.js";
import { CompletionDirectiveModule_name } from "./Types.js";
import { driver as driver_2 } from "./Zsh.js";
import { driver as driver_3 } from "./Fish.js";
import { driver as driver_4 } from "./PowerShell.js";
import { driver as driver_5 } from "./Bash.js";
import { equals } from "fable-library-js/Util.js";
import { ShellModule_all, ShellModule_name } from "../Definition.js";
import { collect } from "fable-library-js/Seq.js";
import { isLetter, isDigit } from "fable-library-js/Char.js";
import { last } from "fable-library-js/Array.js";

/**
 * Gives the completion candidates for the words after the program name.
 * 
 * The last word is the word that the user completes. It can be empty.
 */
export function complete(cli, words) {
    return complete_1(cli, ofSeq(words));
}

/**
 * Writes a completion result for the script of a shell that the library does not support.
 */
export function render(result) {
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

function driver(shell) {
    switch (shell.tag) {
        case 1:
            return driver_2;
        case 2:
            return driver_3;
        case 3:
            return driver_4;
        default:
            return driver_5;
    }
}

/**
 * Gives the text to print for a completion request.
 */
export function answer(cli, words) {
    const words_1 = ofSeq(words);
    const shell_1 = tryFind((shell) => equals(tryHead(words_1), ":" + ShellModule_name(shell)), ShellModule_all);
    if (shell_1 == null) {
        return render(complete_1(cli, words_1));
    }
    else {
        return driver(shell_1).Answer((words_2) => complete_1(cli, words_2), tail(words_1));
    }
}

function isRelativePath(commandName) {
    if ((indexOfAny(commandName, ["/", "\\"]) > 0) && !startsWith(commandName, "~", 4)) {
        return commandName[1] !== ":";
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
export function script(shell, commandName) {
    const driver_1 = driver(shell);
    const functionName = ("_" + (Array.from(collect((character) => {
        let copyOfStruct;
        if ((isDigit(character) ? true : isLetter(character)) ? true : (character === "_")) {
            return character;
        }
        else {
            return ("_" + ((copyOfStruct = (~~character.charCodeAt(0) | 0), format('{0:' + "x" + '}', copyOfStruct)))) + "_";
        }
    }, commandName.split(""))).join(''))) + "_completion";
    const baseName = last(split(commandName, ["/", "\\"]));
    return replace(replace(replace(replace(driver_1.Script, "__GUARD__", isRelativePath(commandName) ? driver_1.Guard : ""), "__FUNCTION__", functionName), "__BASENAME__", baseName), "__COMMAND__", commandName);
}

