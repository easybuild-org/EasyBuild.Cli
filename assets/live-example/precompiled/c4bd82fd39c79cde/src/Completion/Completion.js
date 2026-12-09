
import { complete as complete_1 } from "./Candidates.js";
import { tail, tryHead, tryFind, ofArray, singleton, append, map } from "fable-library-js/List.js";
import { replace, split, format, concat, startsWith, indexOfAny, join, isNullOrEmpty } from "fable-library-js/String.js";
import { CompletionDirectiveModule_name } from "./Types.js";
import { shell as shell_3 } from "./Bash.js";
import { shell as shell_4 } from "./Zsh.js";
import { shell as shell_5 } from "./Fish.js";
import { shell as shell_6 } from "./PowerShell.js";
import { Exception, equals } from "fable-library-js/Util.js";
import { collect } from "fable-library-js/Seq.js";
import { isLetter, isDigit } from "fable-library-js/Char.js";
import { last } from "fable-library-js/Array.js";

/**
 * Gives the completion candidates for the words after the program name.
 * 
 * The last word is the word that the user completes. It can be empty.
 */
export function complete(cli, words) {
    return complete_1(cli, words);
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

const shells = ofArray([["bash", shell_3], ["zsh", shell_4], ["fish", shell_5], ["pwsh", shell_6]]);

/**
 * Gives the text to print for a completion request.
 */
export function answer(cli, words) {
    const shell = tryFind((tupledArg) => equals(tryHead(words), ":" + tupledArg[0]), shells);
    if (shell == null) {
        return render(complete(cli, words));
    }
    else {
        return shell[1].Answer((words_1) => complete(cli, words_1), tail(words));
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
 * Gives the completion script for <c>shell</c>: <c>bash</c>, <c>zsh</c>, <c>fish</c> or <c>pwsh</c>.
 * 
 * The script calls <c>commandName</c> to get the candidates.
 * When it is a relative path, the script calls it only if the file contains <c>easybuild-cli: completion</c>.
 */
export function script(shell, commandName) {
    let shell_2;
    const matchValue = tryFind((tupledArg) => (tupledArg[0] === shell), shells);
    if (matchValue == null) {
        throw new Exception(concat("Unsupported shell \'", shell, "\'") + " (Parameter \'shell\')");
    }
    else {
        shell_2 = matchValue[1];
    }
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
    return replace(replace(replace(replace(shell_2.Script, "__GUARD__", isRelativePath(commandName) ? shell_2.Guard : ""), "__FUNCTION__", functionName), "__BASENAME__", baseName), "__COMMAND__", commandName);
}

