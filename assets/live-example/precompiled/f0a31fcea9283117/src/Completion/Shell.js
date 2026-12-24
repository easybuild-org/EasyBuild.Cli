
import { curry2, physicalHash } from "fable-library-js/Util.js";
import { Record } from "fable-library-js/Types.js";
import { record_type, lambda_type, list_type, string_type } from "fable-library-js/Reflection.js";
import { CompletionDirectiveModule_name, CompletionResult_$reflection } from "./Types.js";
import { join, substring, startsWith } from "fable-library-js/String.js";
import { defaultArg } from "fable-library-js/Option.js";
import { ofArray, append, choose, filter, tryLast } from "fable-library-js/List.js";
import { exists } from "fable-library-js/Seq.js";
import { isControl } from "fable-library-js/Char.js";

/**
 * The completion of one shell.
 */
export class ShellDriver extends Record {
    constructor(Script, Guard, Answer) {
        super();
        this.Script = Script;
        this.Guard = Guard;
        this.Answer = Answer;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function ShellDriver_$reflection() {
    return record_type("EasyBuild.Cli.Shells.ShellDriver", [], ShellDriver, () => [["Script", string_type], ["Guard", string_type], ["Answer", lambda_type(lambda_type(list_type(string_type), CompletionResult_$reflection()), lambda_type(list_type(string_type), string_type))]]);
}

export function ShellDriverModule_without(prefix, text) {
    if (startsWith(text, prefix, 4)) {
        return substring(text, prefix.length);
    }
    else {
        return text;
    }
}

/**
 * Gives the lines that all the scripts read: the directive, the path to complete, the text before the path,
 * <c>kept</c>, then one line for each candidate.
 */
export function ShellDriverModule_answer(complete, words, kept, line) {
    const result = complete(words);
    const current = defaultArg(tryLast(words), "");
    const prefix = startsWith(current, result.PathPrefix, 4) ? result.PathPrefix : "";
    let candidates;
    const list_2 = filter((candidate) => {
        if (ShellDriverModule_without(kept, candidate.Label) !== "") {
            return !exists(isControl, candidate.Label.split(""));
        }
        else {
            return false;
        }
    }, result.Candidates);
    candidates = choose(curry2(line)(result.Directive), list_2);
    return join("\n", append(ofArray([CompletionDirectiveModule_name(result.Directive), ShellDriverModule_without(prefix, current), prefix, kept]), candidates));
}

